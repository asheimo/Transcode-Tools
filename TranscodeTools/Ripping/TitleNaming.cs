// ============================================================
// TitleNaming.cs
// ------------------------------------------------------------
// The naming step, done row by row in the Rip view's title list.
//
// The list is built from the disc's record: one NamingRow per title
// MakeMKV's info run joined (it has a rip name) (IsListed). A copy
// MakeMKV skipped gets no row of its own; a pick of it lands on the
// kept title's row. On a Blu-ray a title no playlist on the disc plays
// gets no row either (Andy, 2026-11-19: "if it's not on a playlist we
// don't care"); MakeMKV's own label is not the test, since it labels
// titles by clip that a playlist does play (MakeMkvInfo). Only the titles named here are ripped, by
// Rip Disc (MakeMkvRip), and a title left unnamed simply isn't. Once
// ripped, or once its rip has failed, a row's # cell turns green or
// red (RipState). A title that failed the info run's check is amber
// from the start, since Rip Disc will refuse it (Andy, 2026-12-20).
//
// The disc's name sits above the list (DiscIdentity): the movie's name,
// typed to fix a badly labelled disc, plus the movie or show picked
// for it with Find, or Find's "No match" line with Movie or TV chosen,
// and on a TV disc the season it holds, chosen on Find (Specials for a
// bonus disc), or that it spans seasons (DiscRecord.SpansSeasons).
// Naming waits for Find (Andy, 2026-11-27): until then the list is
// locked (NamingWaits), unless the disc is Multiple Titles, whose main
// titles are matched in their own rows. Every row has a Type, and the
// Type decides how the title's name is built (TargetName):
//   Main title  the movie's name: "Title (Year) {tmdb-N}" from the
//               match, or the typed name alone with no match. Nothing to
//               type; the Name cell shows it greyed.
//   Edition     the same plus " {edition-Label}"; the Name cell takes
//               the label ("Extended").
//   Extras      Plex's extras types: the typed name, then "-" and the
//               type's suffix ("Making Of-featurette").
// A TV disc (Kind Tv) offers Episode, Special and the extras types
// instead (Andy, 2026-11-27):
//   Episode     picked from the disc's season's episodes in the Name
//               cell ("s01e03 - Title"; RipView's episode picker), or typed
//               in that form: "Show (Year) - s01e03 - Title", in
//               "Show (Year) {tmdb-N}\Season 01\" (TargetFolder). Three
//               episode digits when the season has 100 or more.
//   Special     the same from the show's Specials, season 0, in Season 00.
//   Extras      as above, in the disc's season folder (Season 00 on a
//               Specials disc).
// An episode's season and number are kept on the title (TitleRecord.
// Episode); one picked on another row drops out of the list.
// On a Multiple Titles disc (a double feature) only Main title is
// offered, and each main title takes its own movie name and match in
// its Name cell instead of the disc's.
//
// The type is not stored separately: it is read back from the title's
// episode (Episode or Special) or its stored name, by its {edition-...}
// tag or extras suffix, so a named title with none of these is a Main
// title and a title never named has no type until one is chosen.
//
// One Apply (RipView.Apply_Click) saves every changed row, and the
// disc's name, to the record, the way Remux and Transcode save their
// settings file. A change to the disc's name or match re-saves every
// main title and edition built from it (NeedsSave). Problem() is checked
// on every row being saved and Duplicates() across all the names first;
// any problem stops the whole Apply. Each name saved is added to the
// disc's naming.log (RipView's naming session, RipLog).
// ============================================================

using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace TranscodeTools;

// A row's Type: Main title or Edition, whose names are built from the
// movie's name, or one of Plex's extras types, whose name ends in "-"
// and its suffix. The Label is what the Type dropdown shows.
public sealed record TitleType(string Label, string Suffix)
{
    // The blank line at the top of the Type dropdown: picking it clears the
    // row's type and name, so it looks as it did before a type was chosen,
    // and Apply then clears a saved name (Andy, 2026-12-09, plan item 12).
    // Never kept as a row's type; a single space keeps the line's height.
    public static readonly TitleType None      = new(" ", "");

    public static readonly TitleType MainTitle = new("Main title", "");
    public static readonly TitleType Edition   = new("Edition", "");

    // A TV disc's: an episode of the show, or one of its Specials (season 0).
    public static readonly TitleType Episode   = new("Episode", "");
    public static readonly TitleType Special   = new("Special", "");

    // Plex's extras types, in the order the dropdown and Preferences list
    // them. The suffixes are Plex's own and must match exactly.
    public static readonly IReadOnlyList<TitleType> Extras = new TitleType[]
    {
        new("Behind the Scenes", "behindthescenes"),
        new("Deleted Scene",     "deleted"),
        new("Featurette",        "featurette"),
        new("Interview",         "interview"),
        new("Scene",             "scene"),
        new("Short",             "short"),
        new("Trailer",           "trailer"),
        new("Other",             "other"),
    };

    public bool IsExtra => Suffix.Length > 0;

    // Main title and Edition: named from the movie's name.
    public bool IsMovie => this == MainTitle || this == Edition;

    // Episode and Special: named from the show's name and the episode.
    public bool IsEpisode => this == Episode || this == Special;

    // The extras types not hidden in Preferences, in list order.
    public static List<TitleType> ShownExtras(IEnumerable<string> hiddenSuffixes)
    {
        var hidden = hiddenSuffixes.ToHashSet(StringComparer.OrdinalIgnoreCase);
        return Extras.Where(t => !hidden.Contains(t.Suffix)).ToList();
    }

    // The extras type a name ends in ("Making Of-featurette"), or null.
    public static TitleType? SuffixOf(string name) =>
        Extras.FirstOrDefault(t =>
            name.Length > t.Suffix.Length + 1 &&
            name.EndsWith("-" + t.Suffix, StringComparison.OrdinalIgnoreCase));

    public override string ToString() => Label;
}

// The disc's name above the title list, its match, whether it is a
// movie or a TV show, a show's episode list, and the Multiple Titles box,
// as the rows read them. Holds what was last saved, so a
// change here counts as a change for Apply, the same as a row's.
public sealed class DiscIdentity : INotifyPropertyChanged
{
    private string     _savedName;
    private MediaMatch? _savedMatch;
    private MediaKind? _savedKind;
    private IReadOnlyList<TvEpisode> _savedEpisodes;
    private int?       _savedSeason;
    private bool       _savedSpans;
    private bool       _savedSeasonIsDvd;
    private IReadOnlyList<DvdPlace> _savedDvdOrder;
    private bool       _savedMultiple;

    public DiscIdentity(DiscRecord disc)
    {
        VolumeLabel    = disc.Name;
        _savedName     = disc.DisplayName ?? "";
        _savedMatch    = disc.Match;
        // A match saved before Kind was recorded came from a movie search.
        _savedKind     = disc.Kind ?? (disc.Match != null ? MediaKind.Movie : null);
        _savedEpisodes = disc.Episodes.ToList();
        // A TV disc named before the season was chosen on Find takes it from
        // its named episodes; with none it waits for Find again. A disc that
        // spans seasons has none.
        _savedSpans    = _savedKind == MediaKind.Tv && disc.SpansSeasons;
        _savedDvdOrder = disc.DvdOrder.ToList();
        _savedSeason   = _savedKind == MediaKind.Tv && !_savedSpans ? disc.Season ?? TitleNaming.SeasonOfNamedEpisodes(disc) : null;
        _savedSeasonIsDvd = disc.Season != null && _savedSeason != null && disc.SeasonIsDvd;
        _savedMultiple = disc.MultipleTitles;
        _name     = _savedName;
        _match    = _savedMatch;
        _kind     = _savedKind;
        _episodes = _savedEpisodes;
        _season   = _savedSeason;
        _spans    = _savedSpans;
        _dvdOrder = _savedDvdOrder;
        _seasonIsDvd = _savedSeasonIsDvd;
        _multiple = _savedMultiple;
    }

    public string VolumeLabel { get; }

    // The typed name; "" until one is typed.
    private string _name;
    public string Name
    {
        get => _name;
        set { _name = value; Changed(); }
    }

    private MediaMatch? _match;
    public MediaMatch? Match
    {
        get => _match;
        set { _match = value; Changed(); }
    }

    // Movie or TV show, from Find; null until Find has settled it.
    private MediaKind? _kind;
    public MediaKind? Kind
    {
        get => _kind;
        set { _kind = value; Changed(); }
    }

    // A show's episodes, read from its source when it is picked; empty otherwise.
    private IReadOnlyList<TvEpisode> _episodes;
    public IReadOnlyList<TvEpisode> Episodes
    {
        get => _episodes;
        set { _episodes = value; Changed(); }
    }

    // A TV disc's season, chosen on Find; 0 is Specials. Null until chosen.
    private int? _season;
    public int? Season
    {
        get => _season;
        set { _season = value; Changed(); }
    }

    // Season is a DVD season (DiscRecord.SeasonIsDvd).
    private bool _seasonIsDvd;
    public bool SeasonIsDvd
    {
        get => _seasonIsDvd;
        set { _seasonIsDvd = value; Changed(); }
    }

    // A TV disc holding episodes from more than one season, from Find's
    // box (DiscRecord.SpansSeasons); its Season is then null.
    private bool _spans;
    public bool SpansSeasons
    {
        get => _spans;
        set { _spans = value; Changed(); }
    }

    // A disc spanning seasons, matched on TheTVDB: the show's DVD order,
    // read on Find (DiscRecord.DvdOrder); empty otherwise.
    private IReadOnlyList<DvdPlace> _dvdOrder;
    public IReadOnlyList<DvdPlace> DvdOrder
    {
        get => _dvdOrder;
        set { _dvdOrder = value; Changed(); }
    }

    private bool _multiple;
    public bool Multiple
    {
        get => _multiple;
        set { _multiple = value; Changed(); }
    }

    // Why the title list is locked, as the line shown above it; null when
    // naming can go ahead. A Multiple Titles disc names and matches each
    // main title in its own row, so it never waits for the disc's Find.
    public string? NamingWaits =>
        _multiple            ? null
        : _kind is null      ? "Find the disc first. Naming opens once a match is picked, or Find's No match line."
        : _kind == MediaKind.Tv && _match != null && _episodes.Count == 0
            ? "Find the show again: its episode list has not been read."
        : _kind == MediaKind.Tv && _season is null && !_spans
            ? "Find the show again to choose the season this disc holds."
        : null;

    // A show's name in its episodes' file names: "Title (Year)" from the
    // match (no id; the id is on the show's folder), or the typed name.
    public string ShowName => TitleNaming.ShowName(_name, _match);

    // What the box above the list shows: the typed name, or the volume
    // label until one is typed.
    public string ShownName => _name.Length > 0 ? _name : VolumeLabel;

    // The main title's name, built from the match or the typed name; ""
    // while there is neither.
    public string BaseName => TitleNaming.BaseName(_name, _match, _kind);

    // The name or match differs from the one saved: every main title and
    // edition built from it needs saving again.
    public bool NamingChanged => _name != _savedName || _match != _savedMatch || _kind != _savedKind ||
                                 _season != _savedSeason || _spans != _savedSpans || _seasonIsDvd != _savedSeasonIsDvd ||
                                 !_episodes.SequenceEqual(_savedEpisodes) || !_dvdOrder.SequenceEqual(_savedDvdOrder);

    public bool MultipleChanged => _multiple != _savedMultiple;

    public bool HasChanges => NamingChanged || MultipleChanged;

    public void SaveTo(DiscRecord disc)
    {
        disc.DisplayName    = _name.Length > 0 ? _name : null;
        disc.Match           = _match;
        disc.Kind           = _kind;
        disc.Episodes       = _episodes.ToList();
        disc.SpansSeasons   = _kind == MediaKind.Tv && _spans;
        disc.Season         = _kind == MediaKind.Tv && !_spans ? _season : null;
        disc.SeasonIsDvd    = disc.Season != null && _seasonIsDvd;
        disc.DvdOrder       = _kind == MediaKind.Tv ? _dvdOrder.ToList() : new();
        disc.MultipleTitles = _multiple;
    }

    // Called once saved: it becomes what changes are measured against.
    public void Applied()
    {
        _savedName     = _name;
        _savedMatch    = _match;
        _savedKind     = _kind;
        _savedEpisodes = _episodes;
        _savedSeason   = _season;
        _savedSpans    = _spans;
        _savedDvdOrder = _dvdOrder;
        _savedSeasonIsDvd = _seasonIsDvd;
        _savedMultiple = _multiple;
        Changed(nameof(HasChanges));
    }

    private void Changed([CallerMemberName] string? name = null)
    {
        OnPropertyChanged(name);
        OnPropertyChanged(nameof(ShownName));
        OnPropertyChanged(nameof(BaseName));
        OnPropertyChanged(nameof(ShowName));
        OnPropertyChanged(nameof(NamingWaits));
        OnPropertyChanged(nameof(HasChanges));
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged(string? name) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

// One title in the list.
public sealed class NamingRow : INotifyPropertyChanged
{
    private const string MovieNameHint    = "Movie name";
    private const string EditionHint      = "Edition name (e.g. Extended)";
    private const string NoDiscNameHint   = "Type the movie's name above the list";
    private const string EpisodeHint      = "Pick the episode";
    private const string SpecialHint      = "Pick the special";

    public TitleRecord  Title { get; }
    public DiscIdentity Disc  { get; }

    // The name, type and match last saved, read from the title's stored
    // name: empty and null for a title never named. Moved on by Applied().
    private string     _appliedName;
    private TitleType? _appliedType;
    private MediaMatch? _appliedMatch;

    // Every type the row can offer on a movie disc that is not Multiple
    // Titles, and on a TV disc. Kept, not rebuilt per read (see MainTitleOnly).
    private readonly IReadOnlyList<TitleType> _allChoices;
    private readonly IReadOnlyList<TitleType> _tvChoices;

    // `shownExtras` are the extras types offered in the Type dropdown.
    public NamingRow(TitleRecord title, IReadOnlyList<TitleType> shownExtras, DiscIdentity disc)
    {
        Title = title;
        Disc  = disc;

        if (title.Name.Length == 0)
        {
            _appliedName = "";
            _appliedType = null;
        }
        else if (title.Episode is { } episode)
        {
            _appliedName = TitleNaming.EpisodeLabel(episode);
            _appliedType = episode.Season == 0 ? TitleType.Special : TitleType.Episode;
        }
        else if (TitleType.SuffixOf(title.Name) is { } extra)
        {
            _appliedName = title.Name[..^(extra.Suffix.Length + 1)];
            _appliedType = extra;
        }
        else if (TitleNaming.EditionOf(title.Name) is { } edition)
        {
            _appliedName = edition;
            _appliedType = TitleType.Edition;
        }
        else
        {
            // A main title's cell holds its own movie name, used only on a
            // Multiple Titles disc.
            _appliedName = title.MovieName ?? "";
            _appliedType = TitleType.MainTitle;
        }
        _appliedMatch = title.Match;
        _name  = _appliedName;
        _type  = _appliedType;
        _match = _appliedMatch;

        // A type already saved stays offered even when Preferences hides it.
        var extras = TitleType.Extras.Where(t => shownExtras.Contains(t) || t == _appliedType).ToList();
        _allChoices = new[] { TitleType.None, TitleType.MainTitle, TitleType.Edition }.Concat(extras).ToList();
        _tvChoices  = new[] { TitleType.None, TitleType.Episode,   TitleType.Special }.Concat(extras).ToList();

        // The choices change only with the Multiple Titles box and the disc's
        // kind; raising them on any other change would hand the Type dropdown
        // a new list mid-pick.
        Disc.PropertyChanged += (_, e) =>
        {
            ShownChanged();
            if (e.PropertyName is nameof(DiscIdentity.Multiple) or nameof(DiscIdentity.Kind))
                OnPropertyChanged(nameof(TypeChoices));
        };
    }

    // The one list offered on a Multiple Titles disc. Kept, not rebuilt per
    // read: a new list each time is a new ItemsSource for the Type dropdown,
    // which resets its selection, which sets Type, which raised TypeChoices
    // again - the stack overflow of 2026-11-26.
    private static readonly IReadOnlyList<TitleType> MainTitleOnly = new[] { TitleType.None, TitleType.MainTitle };

    public string Number  => Title.Label;
    public string Runtime => Title.Duration;

    // Shown as the row's tooltip: a failed rip's reason, the info run's
    // note, and on a Blu-ray the titles this one plays in full; null shows
    // none.
    public string? Note
    {
        get
        {
            var lines = new List<string>();
            if (Title.RipError != null)    lines.Add($"Rip failed: {Title.RipError}");
            else if (Title.WaitingFile != null && Title.Name.Length > 0) lines.Add("Ripped, waiting in Ripping for the rest of the disc");
            if (Title.Note.Length > 0)     lines.Add(Title.Note);
            if (Title.Contains.Count > 0)  lines.Add($"Contains titles {string.Join("+", Title.Contains)}");
            return lines.Count > 0 ? string.Join("\n", lines) : null;
        }
    }

    // Colours the # cell: green once ripped, in place or waiting for the
    // rest of the disc, red when its rip failed, amber when it failed the
    // info run's check and so can't be ripped (the reason is in the tooltip).
    public RipState RipState =>
        Title.FileName != null ? RipState.Ripped
        : Title.RipError != null ? RipState.Failed
        : Title.WaitingFile != null && Title.Name.Length > 0 ? RipState.Ripped
        : !Title.Verified ? RipState.CheckFailed
        : RipState.NotRipped;

    // Called after a rip has set or cleared the title's file or error.
    public void RipChanged()
    {
        OnPropertyChanged(nameof(RipState));
        OnPropertyChanged(nameof(Note));
    }

    // What the Name cell edits: an extra's name, an edition's label, an
    // episode as "s01e03 - Title", or on a Multiple Titles disc a main
    // title's movie name.
    private string _name;
    public string Name
    {
        get => _name;
        set { if (_name == value) return; _name = value; Changed(); ShownChanged(); }
    }

    // The Type dropdown's choices: Main title, Edition, then the shown
    // extras types; Main title only on a Multiple Titles disc; Episode,
    // Special, then the extras types on a TV disc. Each list starts with the
    // blank line (TitleType.None).
    public IReadOnlyList<TitleType> TypeChoices =>
        Disc.Multiple ? MainTitleOnly
        : Disc.Kind == MediaKind.Tv ? _tvChoices
        : _allChoices;

    // Null until a type is chosen. Picking the blank line (TitleType.None)
    // empties the type, the name and a Multiple Titles row's match; a saved
    // title is then cleared by Apply (Cleared). A null from the dropdown
    // itself (its list changed under it with the disc's kind) only empties
    // the type, as before: MisfitNames deals with those.
    private TitleType? _type;
    private bool _clearPicked;
    public TitleType? Type
    {
        get => _type;
        set
        {
            if (value == TitleType.None)
            {
                _clearPicked = true;
                _type  = null;
                _name  = "";
                _match = null;
                Changed();
                Changed(nameof(Name));
                OnPropertyChanged(nameof(Match));
                OnPropertyChanged(nameof(Cleared));
                ShownChanged();
                return;
            }
            if (_type == value) return;
            _type = value;
            if (value != null) _clearPicked = false;
            Changed();
            ShownChanged();
            OnPropertyChanged(nameof(Cleared));
        }
    }

    // The blank line was picked on a title saved with a name: Apply clears it.
    public bool Cleared => _clearPicked && _type == null && Title.Name.Length > 0;

    // On a Multiple Titles disc, the movie picked for this main title.
    private MediaMatch? _match;
    public MediaMatch? Match
    {
        get => _match;
        set { if (_match == value) return; _match = value; Changed(); }
    }

    // The type the title was last saved with; null for a title never named.
    // Not the dropdown's value: a change of the disc's kind can blank the
    // dropdown when the saved type isn't in the new list (MisfitNames).
    public TitleType? AppliedType => _appliedType;

    // A main title on an ordinary disc: named from the disc's name, so
    // there is nothing to type in its cell.
    public bool IsNameLocked => _type == TitleType.MainTitle && !Disc.Multiple;

    // The Name cell's text when not being edited: the main title's whole
    // name, or a hint where something is still to be typed.
    public string ShownName =>
        IsNameLocked                 ? (Disc.BaseName.Length > 0 ? Disc.BaseName : NoDiscNameHint)
        : _name.Length > 0           ? _name
        : _type == TitleType.Edition ? EditionHint
        : _type == TitleType.MainTitle ? MovieNameHint
        : _type == TitleType.Episode   ? EpisodeHint
        : _type == TitleType.Special   ? SpecialHint
        : "";

    // Greyed: a locked main title, or a hint.
    public bool IsSubtle => IsNameLocked || (_name.Length == 0 && _type is { IsMovie: true } or { IsEpisode: true });

    // Called once the name is saved: it becomes what the row compares against.
    public void Applied()
    {
        _appliedName  = _name;
        _appliedType  = _type;
        _appliedMatch = _match;
        _clearPicked  = false;
        Changed(nameof(Name));
    }

    // Called once the title's name has been cleared and saved: the row is
    // back to never named.
    public void Unnamed()
    {
        _appliedName  = _name  = "";
        _appliedType  = _type  = null;
        _appliedMatch = _match = null;
        _clearPicked  = false;
        Changed(nameof(Name));
        OnPropertyChanged(nameof(Type));
        OnPropertyChanged(nameof(Match));
        ShownChanged();
    }

    // A name has been typed that differs from the one saved, or emptied on
    // a row that still has a type, which Apply then refuses (MissingName);
    // an emptied name alone never clears a saved one (Andy, 2026-12-09).
    public bool NameChanged => _name != _appliedName && (_name.Trim().Length > 0 || _type != null);

    // A type has been chosen that differs from the one saved.
    public bool TypeChanged => _type != null && _type != _appliedType;

    public bool MatchChanged => _match != _appliedMatch;

    public bool HasChanges => NameChanged || TypeChanged || MatchChanged || Cleared;

    private void ShownChanged()
    {
        OnPropertyChanged(nameof(ShownName));
        OnPropertyChanged(nameof(IsNameLocked));
        OnPropertyChanged(nameof(IsSubtle));
    }

    private void Changed([CallerMemberName] string? name = null)
    {
        OnPropertyChanged(name);
        OnPropertyChanged(nameof(HasChanges));
        OnPropertyChanged(nameof(NameChanged));
        OnPropertyChanged(nameof(TypeChanged));
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged(string? name) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

public enum RipState { NotRipped, Ripped, Failed, CheckFailed }

public static class TitleNaming
{
    // " {edition-Extended}" at the end of a stored name.
    private static readonly Regex EditionTag =
        new(@" \{edition-(?<label>[^{}]+)\}$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    // An episode as the Name cell holds it: "s01e03 - Title", the title
    // optional. Seasons up to four digits, episodes up to three.
    private static readonly Regex EpisodeText =
        new(@"^\s*s(?<s>\d{1,4})e(?<e>\d{1,3})(?:\s*-\s*(?<t>.*?))?\s*$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    // One row per listed title, in title order. `shownExtras` are the
    // extras types the Type dropdown offers.
    public static List<NamingRow> BuildRows(DiscRecord disc, DiscIdentity identity, IReadOnlyList<TitleType> shownExtras) =>
        disc.Titles
            .Where(t => IsListed(t, disc))
            .OrderBy(t => t.Number)
            .ThenBy(t => t.Part)
            .Select(t => new NamingRow(t, shownExtras, identity))
            .ToList();

    // A title the list shows: MakeMKV's info run joined it, it is not a
    // copy MakeMKV skipped, and on a Blu-ray some playlist on the disc
    // plays it. A record from before playlists were read (no OnPlaylist)
    // counts the titles MakeMKV built from a playlist.
    public static bool IsListed(TitleRecord title, DiscRecord disc) =>
        title.RipName != null &&
        title.SameAs == null &&
        (!disc.BluRay || title.OnPlaylist || MakeMkvInfo.PlaylistFile(title.Playlist) != null);

    // The listed titles never named, for rip.log: whether anything worth
    // keeping gets left unnamed is read from these on real discs.
    public static List<TitleRecord> UnnamedListed(DiscRecord disc) =>
        disc.Titles.Where(t => IsListed(t, disc) && t.Name.Length == 0).OrderBy(t => t.Number).ThenBy(t => t.Part).ToList();

    // The folder a named title rips into, under the Output folder: the
    // movie's name, "Title (Year) {tmdb-N}" or the typed name. On a
    // Multiple Titles disc each main title is its own movie, so its folder
    // is its own name; otherwise every title of the disc (main title,
    // editions, extras) shares the disc's. On a TV disc the show's folder,
    // named the same way, and in it the season's: an episode's own season
    // (Season 00 for a special), an extra the disc's (DiscRecord.Season, or
    // on a disc saved before it, its named episodes' season). On a disc that
    // spans seasons an extra goes in the show's folder itself (Andy,
    // 2026-12-08: "if they are truly extras, the show level"). On a DVD
    // season disc the extras' folder is numbered like the DVD season
    // (Andy, 2026-12-09: "DVD Season 3" -> Season 03). "" when
    // there is no name to make it from, or no season for an extra.
    public static string TargetFolder(TitleRecord title, DiscRecord disc)
    {
        if (disc.MultipleTitles) return title.Name;
        var folder = BaseName(disc.DisplayName ?? "", disc.Match, disc.Kind);
        if (disc.Kind != MediaKind.Tv || folder.Length == 0) return folder;
        if (title.Episode is { } episode) return Path.Combine(folder, SeasonFolder(episode.Season));
        if (disc.SpansSeasons) return folder;
        return (disc.Season ?? SeasonOfNamedEpisodes(disc)) is int season
            ? Path.Combine(folder, SeasonFolder(season))
            : "";
    }

    public static string SeasonFolder(int season) => $"Season {season:00}";

    public static string SeasonLabel(int season) => season == 0 ? "Specials" : $"Season {season}";

    // What the match line, the status line and naming.log say about a TV
    // disc's season: ", Season 1", ", DVD Season 1", ", Specials", ", more
    // than one season", or "" when none is set.
    public static string SeasonText(int? season, bool spans, bool dvd) =>
        spans ? ", more than one season"
        : season is int s ? (dvd && s > 0 ? $", DVD Season {s}" : $", {SeasonLabel(s)}")
        : "";

    // The season box's line for a DVD season: "DVD Season 1 (aired seasons
    // 1-2)", from the aired seasons of its episodes (specials aside).
    public static string DvdSeasonLabel(int dvdSeason, IReadOnlyCollection<DvdPlace> dvdOrder)
    {
        var aired = dvdOrder.Where(p => p.Disc == dvdSeason && p.Season > 0)
                            .Select(p => p.Season).Distinct().OrderBy(s => s).ToList();
        var span  = aired.Count switch
        {
            0 => "",
            1 => $" (aired season {aired[0]})",
            _ when aired[^1] - aired[0] == aired.Count - 1 => $" (aired seasons {aired[0]}-{aired[^1]})",
            _ => $" (aired seasons {string.Join(", ", aired)})",
        };
        return $"DVD Season {dvdSeason}{span}";
    }

    // The season of a TV disc named before the season was chosen on Find:
    // that of its named episodes (the earliest, though Apply allowed only
    // one), or Specials when only specials are named; null with neither.
    public static int? SeasonOfNamedEpisodes(DiscRecord disc)
    {
        var named = disc.Titles.Where(t => t.Episode != null).Select(t => t.Episode!.Season).ToList();
        return named.Where(s => s > 0).Select(s => (int?)s).Min() ?? (named.Count > 0 ? 0 : null);
    }

    // A show's name in its episodes' file names: "Title (Year)" from a
    // match, with no id (the id is on the show's folder), or the typed name
    // alone without one.
    public static string ShowName(string typed, MediaMatch? match)
    {
        if (match is null) return typed.Trim();
        var year = match.Year.Length > 0 ? $" ({match.Year})" : "";
        return $"{FileSafe(match.Title)}{year}";
    }

    // How the episode list and the Name cell show an episode: "s01e03 - Title".
    public static string EpisodeLabel(TvEpisode episode) =>
        episode.Title.Length > 0
            ? $"s{episode.Season:00}e{episode.Episode:00} - {episode.Title}"
            : $"s{episode.Season:00}e{episode.Episode:00}";

    // The episode a Name cell's text names, or null when it isn't in the
    // "s01e03 - Title" form.
    public static TvEpisode? ParseEpisode(string text) =>
        EpisodeText.Match(text) is { Success: true } m
            ? new TvEpisode(int.Parse(m.Groups["s"].Value), int.Parse(m.Groups["e"].Value), m.Groups["t"].Value.Trim())
            : null;

    // An episode's file name without ".mkv": "Show (Year) - s01e03 - Title".
    // Three episode digits when the season has 100 or more episodes on its source
    // (or, with no list, when the number itself needs them). The "/" or "|"
    // between the parts of a combined episode's title becomes " - " rather
    // than being dropped; symbols such as ■ and ♥ are kept as the source has them
    // (Andy, 2026-11-27; G-T4).
    public static string EpisodeFileName(string show, TvEpisode episode, IEnumerable<TvEpisode> showEpisodes)
    {
        var digits = episode.Episode >= 100 || showEpisodes.Count(e => e.Season == episode.Season) >= 100 ? 3 : 2;
        var code   = $"s{episode.Season:00}e{episode.Episode.ToString(new string('0', digits))}";
        var title  = FileSafe(episode.Title.Replace("/", " - ").Replace("|", " - "));
        return title.Length > 0 ? $"{show} - {code} - {title}" : $"{show} - {code}";
    }

    // The episode a row names as it stands, saved or being changed: an
    // Episode or Special row's text, read as "s01e03 - Title"; null for any
    // other row or text not in that form.
    public static TvEpisode? RowEpisode(NamingRow row) =>
        row.Type is { IsEpisode: true } ? ParseEpisode(row.Name) : null;

    // The list the row's episode picker offers: the disc's season's
    // episodes for an Episode row (none on a Specials disc), the show's
    // Specials for a Special row, less any on another row (Andy,
    // 2026-11-27: clear that row to get it back). A disc holds one season,
    // chosen on Find (Andy, 2026-11-30); Specials aren't bound to it. A disc
    // that spans seasons offers every season's episodes, unless it has a DVD
    // order and another row already holds an episode on one of its discs:
    // then only that disc's episodes (or specials), in disc order (Andy,
    // 2026-12-09, part 4). `everySeason` lifts that, for the picker's "Show
    // every season" line.
    public static List<string> EpisodeChoices(NamingRow row, IReadOnlyCollection<NamingRow> rows, bool everySeason = false)
    {
        var taken = rows.Where(r => !ReferenceEquals(r, row))
                        .Select(RowEpisode)
                        .Where(e => e != null)
                        .Select(e => (e!.Season, e.Episode))
                        .ToHashSet();
        var specials = row.Type == TitleType.Special;
        var season   = row.Disc.Season;
        var anySeason = row.Disc.SpansSeasons || row.Disc.SeasonIsDvd;
        IEnumerable<TvEpisode> offered = row.Disc.Episodes
            .Where(e => specials ? e.Season == 0 : e.Season > 0 && (anySeason || e.Season == season));
        if (!specials && row.Disc.SeasonIsDvd && season is int dvdSeason)
        {
            // A DVD season's episodes, in DVD order, each by its aired number.
            var byKey = offered.GroupBy(e => (e.Season, e.Episode)).ToDictionary(g => g.Key, g => g.First());
            offered = row.Disc.DvdOrder
                .Where(p => p.Disc == dvdSeason && byKey.ContainsKey((p.Season, p.Episode)))
                .OrderBy(p => p.Position)
                .Select(p => byKey[(p.Season, p.Episode)]);
        }
        else if (!everySeason && DvdDiscFor(row, rows) is int dvdDisc)
        {
            var byKey = offered.GroupBy(e => (e.Season, e.Episode)).ToDictionary(g => g.Key, g => g.First());
            offered = row.Disc.DvdOrder
                .Where(p => p.Disc == dvdDisc && byKey.ContainsKey((p.Season, p.Episode)))
                .OrderBy(p => p.Position)
                .Select(p => byKey[(p.Season, p.Episode)]);
        }
        return offered
            .Where(e => !taken.Contains((e.Season, e.Episode)))
            .Select(EpisodeLabel)
            .ToList();
    }

    // The DVD order's disc the other rows' episodes are on, which narrows
    // `row`'s list: the first other row (in list order) whose episode is in
    // the disc's DVD order. Null with no DVD order or no such row, so the
    // row that set the disc sees the whole list again. Only a disc that
    // spans seasons is narrowed this way; any other picks its DVD season.
    public static int? DvdDiscFor(NamingRow row, IReadOnlyCollection<NamingRow> rows) =>
        row.Disc.SpansSeasons ? DvdDiscOf(rows.Where(r => !ReferenceEquals(r, row)), row.Disc.DvdOrder) : null;

    // The DVD order's disc of the first row whose episode is on one.
    public static int? DvdDiscOf(IEnumerable<NamingRow> rows, IReadOnlyCollection<DvdPlace> dvdOrder)
    {
        if (dvdOrder.Count == 0) return null;
        var discOf = dvdOrder.GroupBy(p => (p.Season, p.Episode)).ToDictionary(g => g.Key, g => g.First().Disc);
        foreach (var row in rows)
            if (RowEpisode(row) is { } episode && discOf.TryGetValue((episode.Season, episode.Episode), out var disc))
                return disc;
        return null;
    }

    // Across the rows: one episode on two rows, and episodes outside the
    // disc's season (a disc holds one, chosen on Find; specials aside).
    // One line each.
    public static List<string> EpisodeProblems(IReadOnlyCollection<NamingRow> rows)
    {
        var named = rows.Select(r => (Row: r, Episode: RowEpisode(r)))
                        .Where(x => x.Episode != null)
                        .ToList();
        var problems = named
            .GroupBy(x => (x.Episode!.Season, x.Episode.Episode))
            .Where(g => g.Count() > 1)
            .Select(g => $"Titles {string.Join(", ", g.Select(x => x.Row.Number))}: the same episode, " +
                         $"s{g.Key.Season:00}e{g.Key.Episode:00}.")
            .ToList();
        // One line per episode, then the rule (the layout of G-T9's message).
        // A disc that spans seasons has no season to hold its episodes to; a
        // DVD season holds the episodes TheTVDB's DVD order puts in it.
        var disc    = rows.FirstOrDefault()?.Disc;
        var season  = disc?.Season;
        var onDvd   = disc is { SeasonIsDvd: true }
            ? disc.DvdOrder.Where(p => p.Disc == season).Select(p => (p.Season, p.Episode)).ToHashSet()
            : null;
        var outside = named.Where(x => x.Episode!.Season > 0 &&
                                       (onDvd != null ? !onDvd.Contains((x.Episode.Season, x.Episode.Episode))
                                                      : x.Episode.Season != season)).ToList();
        var seasonName = onDvd != null ? $"DVD Season {season}" : season is int s ? SeasonLabel(s) : "";
        if (season is int && outside.Count > 0)
            problems.Add($"This disc is set to {seasonName}, but these episodes are not:\n\n" +
                         string.Join("\n", outside.Select(x => $"title {x.Row.Number}  {EpisodeLabel(x.Episode!)}")) +
                         "\n\nAll the episodes on one disc must be from its season. Find the show again to change the season.");
        return problems;
    }

    // "Did you mean" for an episode typed rather than picked: the show's
    // entry with the same season and number, or else the one entry in the
    // same season whose title matches ignoring case and punctuation. Null
    // when neither is found, or when the entry is already on another row.
    // No nearest-spelling match: that would be a guess (Andy, 2026-11-27).
    public static TvEpisode? Suggestion(TvEpisode typed, IReadOnlyCollection<TvEpisode> showEpisodes, ISet<(int, int)> taken)
    {
        var byNumber = showEpisodes.FirstOrDefault(e => e.Season == typed.Season && e.Episode == typed.Episode);
        if (byNumber != null)
            return taken.Contains((byNumber.Season, byNumber.Episode)) ? null : byNumber;

        var key = Plain(typed.Title);
        if (key.Length == 0) return null;
        var byTitle = showEpisodes.Where(e => e.Season == typed.Season && Plain(e.Title) == key).ToList();
        return byTitle is [var only] && !taken.Contains((only.Season, only.Episode)) ? only : null;
    }

    // Letters and digits only, lower case: "Prepare for the Interview!" and
    // "PREPARE FOR THE INTERVIEW" read the same.
    private static string Plain(string text) =>
        new string(text.Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());

    // Named titles whose type doesn't fit the disc any more: a main title
    // or edition on a TV disc, an episode or special on a movie disc. These
    // come from names given before the disc's kind was known (Andy,
    // 2026-11-27: Apply offers to clear them). Judged by the type the title
    // was saved with, not the dropdown's: when the kind changes, a saved
    // type missing from the new list leaves the dropdown blank (G-T8,
    // 2026-11-28: a main title on a disc turned TV went unlisted).
    public static List<NamingRow> MisfitNames(IEnumerable<NamingRow> rows) =>
        rows.Where(r => r.Title.Name.Length > 0 && !r.Disc.Multiple && r.Disc.Kind is { } kind &&
                        (kind == MediaKind.Tv ? r.AppliedType is { IsMovie: true } : r.AppliedType is { IsEpisode: true }))
            .ToList();

    // The episodes being saved that were typed rather than picked from the
    // show's list (or typed on a disc with no match), as lines for Apply's
    // and Rip Disc's confirm. A warning, not a block (Andy, 2026-11-26).
    public static List<string> TypedEpisodes(IEnumerable<(string Number, TvEpisode Episode)> episodes, IReadOnlyCollection<TvEpisode> showEpisodes) =>
        episodes.Where(x => !showEpisodes.Contains(x.Episode))
                .Select(x => $"  title {x.Number}  {EpisodeLabel(x.Episode)}")
                .ToList();

    // The edition label a stored name ends in, or null.
    public static string? EditionOf(string name) =>
        EditionTag.Match(name) is { Success: true } m ? m.Groups["label"].Value : null;

    // A movie's or show's name as Plex matches it: "Title (Year) {tmdb-N}"
    // (or {tvdb-N} on a show; MediaMatch.TagFor) from a match, or the typed
    // name alone without one. A TheTVDB movie with no TMDB id has no tag.
    // "" with neither.
    public static string BaseName(string typed, MediaMatch? match, MediaKind? kind)
    {
        if (match is null) return typed.Trim();
        var year = match.Year.Length > 0 ? $" ({match.Year})" : "";
        var tag  = match.TagFor(kind ?? MediaKind.Movie);
        return tag.Length > 0 ? $"{FileSafe(match.Title)}{year} {tag}" : $"{FileSafe(match.Title)}{year}";
    }

    // A source's title made usable as a file name: a colon becomes " -" (as in
    // "Mission - Impossible"), any other character Windows refuses is
    // dropped, and runs of spaces and a trailing space or dot go.
    public static string FileSafe(string title)
    {
        var text = title.Replace(":", " -");
        var invalid = Path.GetInvalidFileNameChars();
        text = new string(text.Where(c => !invalid.Contains(c)).ToArray());
        text = Regex.Replace(text, @"\s{2,}", " ");
        return text.Trim().TrimEnd('.').Trim();
    }

    // The row is saved by Apply: it has changes of its own, or it is a
    // main title or edition already named from the disc's name, which has
    // changed, or a named title on a disc whose Multiple Titles box has.
    // An episode or special is re-saved the same way, its name holding the
    // show's. Nothing is saved while naming waits.
    public static bool NeedsSave(NamingRow row) =>
        row.Disc.NamingWaits == null &&
        (row.HasChanges ||
         (row.Title.Name.Length > 0 && row.Type is { IsMovie: true } or { IsEpisode: true } &&
         (row.Disc.MultipleChanged || (!row.Disc.Multiple && row.Disc.NamingChanged))));

    // A row with a type but nothing in its Name cell, where a name is needed
    // (not a main title named from the disc): Apply refuses it (Andy,
    // 2026-12-09); the blank line at the top of Type clears the row.
    public static string? MissingName(NamingRow row) =>
        row.Type is { } type && !row.IsNameLocked && row.Name.Trim().Length == 0
            ? $"Title {row.Number} with Type {type.Label} has no name. Either enter a name or clear the type."
            : null;

    // Why the row can't be saved, or null when it can.
    public static string? Problem(NamingRow row)
    {
        if (row.Type is null)
            return "No type is chosen.";
        if (row.Disc.Multiple && row.Type != TitleType.MainTitle)
            return "A Multiple Titles disc takes main titles only.";
        if (!row.Disc.Multiple && row.Disc.Kind == MediaKind.Tv && row.Type is { IsMovie: true })
            return "A TV disc takes episodes, specials and extras: choose its type again.";
        if (row.Disc.Kind != MediaKind.Tv && row.Type is { IsEpisode: true })
            return "Episodes and specials are for a TV disc.";

        if (row.Type is { IsEpisode: true })
        {
            if (row.Disc.ShowName.Length == 0)
                return "The show has no name: type it above the title list.";
            if (ParseEpisode(row.Name) is not { } episode)
                return "Pick the episode from the list, or type it as s01e03 - Title.";
            if (row.Type == TitleType.Special && episode.Season != 0)
                return "A special is in season 0 (s00e05). Choose Episode for a season's episode.";
            if (row.Type == TitleType.Episode && episode.Season == 0)
                return "Season 0 holds the specials: choose Special in the Type column.";
            return null;
        }

        if (row.IsNameLocked)
            return row.Disc.BaseName.Length == 0
                ? "The movie has no name: type it above the title list."
                : FileNameProblem(row.Disc.BaseName);

        var name = StripExtension(row.Name);
        if (name.Trim().Length == 0)
            return row.Type == TitleType.Edition   ? "The edition name is empty."
                 : row.Type == TitleType.MainTitle ? "The movie name is empty."
                 : "The name is empty.";
        if (FileNameProblem(name) is { } problem)
            return problem;
        if (row.Type == TitleType.Edition && name.IndexOfAny(new[] { '{', '}' }) >= 0)
            return "The edition name can't contain { or }.";
        if (TitleType.SuffixOf(name) is { } suffix)
            return $"The name ends in \"-{suffix.Suffix}\", which Plex reads as a type. Choose the type in the Type column instead.";
        return null;
    }

    internal static string? FileNameProblem(string name)
    {
        if (name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            return "The name contains a character Windows does not allow in a file name: \\ / : * ? \" < > |";
        if (name.EndsWith(' ') || name.EndsWith('.'))
            return "The name ends with a space or a dot, which Windows drops from file names.";
        return null;
    }

    // Titles that would end up with the same name, as one line per name.
    // A row being saved counts with its new name, any other with the name
    // already saved; titles never named are left out. A row being saved
    // that Problem() refuses is left out too: its problem is already
    // listed, and it has no name to build (G-T3, 2026-11-28: "hello" in an
    // Episode row reached EpisodeFileName with no episode and crashed).
    public static List<string> Duplicates(IEnumerable<NamingRow> rows) =>
        rows.Where(r => !NeedsSave(r) || Problem(r) == null)
            .Select(r => (Row: r, Name: NeedsSave(r) ? TargetName(r) : r.Title.Name))
            .Where(x => x.Name.Length > 0)
            .GroupBy(x => x.Name, StringComparer.OrdinalIgnoreCase)
            .Where(g => g.Count() > 1)
            .Select(g => $"Titles {string.Join(", ", g.Select(x => x.Row.Number))}: the same name, \"{g.Key}\".")
            .ToList();

    public static string StripExtension(string name) =>
        name.EndsWith(".mkv", StringComparison.OrdinalIgnoreCase) ? name[..^4] : name;

    // The name the title is saved under, built from its type. Its rip
    // will be this plus ".mkv".
    public static string TargetName(NamingRow row)
    {
        var typed = StripExtension(row.Name).Trim();
        if (row.Type is { IsEpisode: true })
            return EpisodeFileName(row.Disc.ShowName, ParseEpisode(row.Name)!, row.Disc.Episodes);
        if (row.Type == TitleType.MainTitle)
            return row.Disc.Multiple ? BaseName(typed, row.Match, MediaKind.Movie) : row.Disc.BaseName;
        if (row.Type == TitleType.Edition)
            return $"{row.Disc.BaseName} {{edition-{typed}}}";
        return StripExtension(row.Name) + (row.Type is { IsExtra: true } t ? "-" + t.Suffix : "");
    }

    // Puts the row's name on its title and returns the naming.log line for
    // it. The caller saves the record, and only once that has worked moves
    // the row on (Applied) and writes the line, so a failed save leaves the
    // row showing its change.
    public static string SetName(NamingRow row)
    {
        var old = row.Title.Name;
        row.Title.Name = TargetName(row);
        var ownMovie = row.Disc.Multiple && row.Type == TitleType.MainTitle;
        row.Title.MovieName = ownMovie ? StripExtension(row.Name).Trim() : null;
        row.Title.Match     = ownMovie ? row.Match : null;
        row.Title.Episode   = row.Type is { IsEpisode: true } ? ParseEpisode(row.Name) : null;
        return old.Length == 0
            ? $"title {row.Number} named \"{row.Title.Name}\""
            : $"title {row.Number} renamed \"{old}\" -> \"{row.Title.Name}\"";
    }

    // The named titles with no ripped file yet.
    // A movie's main titles and editions carry a resolution label, as Remux
    // adds it to them (Andy, 2026-12-22); extras and a TV disc's titles
    // don't (ResolutionLabel, MakeMkvRip).
    public static bool IsLabelled(TitleRecord title, DiscRecord disc) =>
        disc.Kind != MediaKind.Tv && title.Episode == null && TitleType.SuffixOf(title.Name) == null;

    // `target` with its resolution label last, after any edition tag, as Plex
    // reads it: "Title (Year) {edition-X}-1080p.mkv".
    public static string WithLabel(string target, string label) =>
        Path.Combine(Path.GetDirectoryName(target)!, Path.GetFileNameWithoutExtension(target) + "-" + label + ".mkv");

    public static List<TitleRecord> NamedNotRipped(DiscRecord disc) =>
        disc.Titles.Where(t => t.Name.Length > 0 && t.FileName == null).ToList();
}
