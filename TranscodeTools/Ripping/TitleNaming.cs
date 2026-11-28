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
// Complete (MakeMkvRip), and a title left unnamed simply isn't. Once
// ripped, or once its rip has failed, a row's # cell turns green or
// red (RipState).
//
// The disc's name sits above the list (DiscIdentity): the movie's name,
// typed to fix a badly labelled disc, plus the TMDB movie or show picked
// for it with Find, or Find's "No match" line with Movie or TV chosen.
// Naming waits for Find (Andy, 2026-11-27): until then the list is
// locked (NamingWaits), unless the disc is Multiple Titles, whose main
// titles are matched in their own rows. A TV disc stays locked too until
// episode naming is built. Every row has a Type, and the Type decides how the title's
// name is built (TargetName):
//   Main title  the movie's name: "Title (Year) {tmdb-N}" from the TMDB
//               match, or the typed name alone with no match. Nothing to
//               type; the Name cell shows it greyed.
//   Edition     the same plus " {edition-Label}"; the Name cell takes
//               the label ("Extended").
//   Extras      Plex's extras types: the typed name, then "-" and the
//               type's suffix ("Making Of-featurette").
// On a Multiple Titles disc (a double feature) only Main title is
// offered, and each main title takes its own movie name and match in
// its Name cell instead of the disc's.
//
// The type is not stored separately: it is read back from the stored
// name, by its {edition-...} tag or extras suffix, so a named title with
// neither is a Main title and a title never named has no type until one
// is chosen.
//
// One Apply (RipView.Apply_Click) saves every changed row, and the
// disc's name, to the record, the way Remux and Transcode save their
// settings file. A change to the disc's name or match re-saves every
// main title and edition built from it (NeedsSave). Problem() is checked
// on every row being saved and Duplicates() across all the names first;
// any problem stops the whole Apply. Each name saved is added to the
// disc's naming.log, beside the info.log of its last run.
// ============================================================

using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;

namespace TranscodeTools;

// A row's Type: Main title or Edition, whose names are built from the
// movie's name, or one of Plex's extras types, whose name ends in "-"
// and its suffix. The Label is what the Type dropdown shows.
public sealed record TitleType(string Label, string Suffix)
{
    public static readonly TitleType MainTitle = new("Main title", "");
    public static readonly TitleType Edition   = new("Edition", "");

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

// The disc's name above the title list, its TMDB match, whether it is a
// movie or a TV show, and the Multiple Titles box, as the rows read them. Holds what was last saved, so a
// change here counts as a change for Apply, the same as a row's.
public sealed class DiscIdentity : INotifyPropertyChanged
{
    private string     _savedName;
    private TmdbMatch? _savedMatch;
    private MediaKind? _savedKind;
    private bool       _savedMultiple;

    public DiscIdentity(DiscRecord disc)
    {
        VolumeLabel    = disc.Name;
        _savedName     = disc.DisplayName ?? "";
        _savedMatch    = disc.Tmdb;
        // A match saved before Kind was recorded came from a movie search.
        _savedKind     = disc.Kind ?? (disc.Tmdb != null ? MediaKind.Movie : null);
        _savedMultiple = disc.MultipleTitles;
        _name     = _savedName;
        _match    = _savedMatch;
        _kind     = _savedKind;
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

    private TmdbMatch? _match;
    public TmdbMatch? Match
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
        : _kind is null      ? "Find the disc first. Naming opens once a TMDB match is picked, or Find's No match line."
        : _kind == MediaKind.Tv ? "This disc is a TV show. Naming episodes is not built yet."
        : null;

    // What the box above the list shows: the typed name, or the volume
    // label until one is typed.
    public string ShownName => _name.Length > 0 ? _name : VolumeLabel;

    // The main title's name, built from the match or the typed name; ""
    // while there is neither.
    public string BaseName => TitleNaming.BaseName(_name, _match);

    // The name or match differs from the one saved: every main title and
    // edition built from it needs saving again.
    public bool NamingChanged => _name != _savedName || _match != _savedMatch || _kind != _savedKind;

    public bool MultipleChanged => _multiple != _savedMultiple;

    public bool HasChanges => NamingChanged || MultipleChanged;

    public void SaveTo(DiscRecord disc)
    {
        disc.DisplayName    = _name.Length > 0 ? _name : null;
        disc.Tmdb           = _match;
        disc.Kind           = _kind;
        disc.MultipleTitles = _multiple;
    }

    // Called once saved: it becomes what changes are measured against.
    public void Applied()
    {
        _savedName     = _name;
        _savedMatch    = _match;
        _savedKind     = _kind;
        _savedMultiple = _multiple;
        Changed(nameof(HasChanges));
    }

    private void Changed([CallerMemberName] string? name = null)
    {
        OnPropertyChanged(name);
        OnPropertyChanged(nameof(ShownName));
        OnPropertyChanged(nameof(BaseName));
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

    public TitleRecord  Title { get; }
    public DiscIdentity Disc  { get; }

    // The name, type and match last saved, read from the title's stored
    // name: empty and null for a title never named. Moved on by Applied().
    private string     _appliedName;
    private TitleType? _appliedType;
    private TmdbMatch? _appliedMatch;

    // Every type the row can offer while the disc is not Multiple Titles.
    private readonly IReadOnlyList<TitleType> _allChoices;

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
        _appliedMatch = title.Tmdb;
        _name  = _appliedName;
        _type  = _appliedType;
        _match = _appliedMatch;

        // A type already saved stays offered even when Preferences hides it.
        _allChoices = new[] { TitleType.MainTitle, TitleType.Edition }
            .Concat(TitleType.Extras.Where(t => shownExtras.Contains(t) || t == _appliedType))
            .ToList();

        // The choices change only with the Multiple Titles box; raising them on
        // any other change would hand the Type dropdown a new list mid-pick.
        Disc.PropertyChanged += (_, e) =>
        {
            ShownChanged();
            if (e.PropertyName == nameof(DiscIdentity.Multiple))
                OnPropertyChanged(nameof(TypeChoices));
        };
    }

    // The one list offered on a Multiple Titles disc. Kept, not rebuilt per
    // read: a new list each time is a new ItemsSource for the Type dropdown,
    // which resets its selection, which sets Type, which raised TypeChoices
    // again - the stack overflow of 2026-11-26.
    private static readonly IReadOnlyList<TitleType> MainTitleOnly = new[] { TitleType.MainTitle };

    public string Number  => Title.Number.ToString();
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
            if (Title.Note.Length > 0)     lines.Add(Title.Note);
            if (Title.Contains.Count > 0)  lines.Add($"Contains titles {string.Join("+", Title.Contains)}");
            return lines.Count > 0 ? string.Join("\n", lines) : null;
        }
    }

    // Colours the # cell: green once ripped, red when its rip failed.
    public RipState RipState =>
        Title.FileName != null ? RipState.Ripped
        : Title.RipError != null ? RipState.Failed
        : RipState.NotRipped;

    // Called after a rip has set or cleared the title's file or error.
    public void RipChanged()
    {
        OnPropertyChanged(nameof(RipState));
        OnPropertyChanged(nameof(Note));
    }

    // What the Name cell edits: an extra's name, an edition's label, or on
    // a Multiple Titles disc a main title's movie name.
    private string _name;
    public string Name
    {
        get => _name;
        set { if (_name == value) return; _name = value; Changed(); ShownChanged(); }
    }

    // The Type dropdown's choices: Main title, Edition, then the shown
    // extras types; Main title only on a Multiple Titles disc.
    public IReadOnlyList<TitleType> TypeChoices =>
        Disc.Multiple ? MainTitleOnly : _allChoices;

    // Null until a type is chosen.
    private TitleType? _type;
    public TitleType? Type
    {
        get => _type;
        set { if (_type == value) return; _type = value; Changed(); ShownChanged(); }
    }

    // On a Multiple Titles disc, the TMDB movie picked for this main title.
    private TmdbMatch? _match;
    public TmdbMatch? Match
    {
        get => _match;
        set { if (_match == value) return; _match = value; Changed(); }
    }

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
        : "";

    // Greyed: a locked main title, or a hint.
    public bool IsSubtle => IsNameLocked || (_name.Length == 0 && _type is { IsMovie: true });

    // Called once the name is saved: it becomes what the row compares against.
    public void Applied()
    {
        _appliedName  = _name;
        _appliedType  = _type;
        _appliedMatch = _match;
        Changed(nameof(Name));
    }

    // A name has been typed that differs from the one saved.
    public bool NameChanged => _name.Trim().Length > 0 && _name != _appliedName;

    // A type has been chosen that differs from the one saved.
    public bool TypeChanged => _type != null && _type != _appliedType;

    public bool MatchChanged => _match != _appliedMatch;

    public bool HasChanges => NameChanged || TypeChanged || MatchChanged;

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

public enum RipState { NotRipped, Ripped, Failed }

public static class TitleNaming
{
    public const string LogFileName = "naming.log";

    // " {edition-Extended}" at the end of a stored name.
    private static readonly Regex EditionTag =
        new(@" \{edition-(?<label>[^{}]+)\}$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    // One row per listed title, in title order. `shownExtras` are the
    // extras types the Type dropdown offers.
    public static List<NamingRow> BuildRows(DiscRecord disc, DiscIdentity identity, IReadOnlyList<TitleType> shownExtras) =>
        disc.Titles
            .Where(t => IsListed(t, disc))
            .OrderBy(t => t.Number)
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
        disc.Titles.Where(t => IsListed(t, disc) && t.Name.Length == 0).OrderBy(t => t.Number).ToList();

    // The movie folder a named title rips into, under the Output folder:
    // the movie's name, "Title (Year) {tmdb-N}" or the typed name. On a
    // Multiple Titles disc each main title is its own movie, so its folder
    // is its own name; otherwise every title of the disc (main title,
    // editions, extras) shares the disc's. "" when there is no movie name
    // to make it from.
    public static string MovieFolder(TitleRecord title, DiscRecord disc) =>
        disc.MultipleTitles ? title.Name : BaseName(disc.DisplayName ?? "", disc.Tmdb);

    // The edition label a stored name ends in, or null.
    public static string? EditionOf(string name) =>
        EditionTag.Match(name) is { Success: true } m ? m.Groups["label"].Value : null;

    // A movie's name as Plex matches it: "Title (Year) {tmdb-N}" from a
    // TMDB match, or the typed name alone without one. "" with neither.
    public static string BaseName(string typed, TmdbMatch? match)
    {
        if (match is null) return typed.Trim();
        var year = match.Year.Length > 0 ? $" ({match.Year})" : "";
        return $"{FileSafe(match.Title)}{year} {{tmdb-{match.Id}}}";
    }

    // A TMDB title made usable as a file name: a colon becomes " -" (as in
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
    // Nothing is saved while naming waits: a TV pick saves only the disc's
    // match and leaves names given before Find-first as they are.
    public static bool NeedsSave(NamingRow row) =>
        row.Disc.NamingWaits == null &&
        (row.HasChanges ||
        (row.Title.Name.Length > 0 && row.Type is { IsMovie: true } &&
         (row.Disc.MultipleChanged || (!row.Disc.Multiple && row.Disc.NamingChanged))));

    // Why the row can't be saved, or null when it can.
    public static string? Problem(NamingRow row)
    {
        if (row.Type is null)
            return "No type is chosen.";
        if (row.Disc.Multiple && row.Type != TitleType.MainTitle)
            return "A Multiple Titles disc takes main titles only.";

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

    private static string? FileNameProblem(string name)
    {
        if (name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            return "The name contains a character Windows does not allow in a file name: \\ / : * ? \" < > |";
        if (name.EndsWith(' ') || name.EndsWith('.'))
            return "The name ends with a space or a dot, which Windows drops from file names.";
        return null;
    }

    // Titles that would end up with the same name, as one line per name.
    // A row being saved counts with its new name, any other with the name
    // already saved; titles never named are left out.
    public static List<string> Duplicates(IEnumerable<NamingRow> rows) =>
        rows.Select(r => (Row: r, Name: NeedsSave(r) ? TargetName(r) : r.Title.Name))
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
        if (row.Type == TitleType.MainTitle)
            return row.Disc.Multiple ? BaseName(typed, row.Match) : row.Disc.BaseName;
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
        row.Title.Tmdb      = ownMovie ? row.Match : null;
        return old.Length == 0
            ? $"title {row.Number} named \"{row.Title.Name}\""
            : $"title {row.Number} renamed \"{old}\" -> \"{row.Title.Name}\"";
    }

    // The named titles with no ripped file yet.
    public static List<TitleRecord> NamedNotRipped(DiscRecord disc) =>
        disc.Titles.Where(t => t.Name.Length > 0 && t.FileName == null).ToList();

    // Adds a line to the disc's naming.log, in the log folder of its last
    // run. A record from before that folder was recorded gets a new run
    // folder, which is then kept on the record.
    public static void Log(DiscRecord disc, string backupFolder, string line) =>
        File.AppendAllText(Path.Combine(LogFolder(disc, backupFolder), LogFileName),
                           $"{DateTime.Now:yyyy-MM-dd HH:mm:ss}  {line}{Environment.NewLine}",
                           Encoding.UTF8);

    // The disc's log folder, where naming.log and rip.log go beside the
    // info.log of its last run; created if missing. A record from before
    // that folder was recorded gets a new run folder, kept on the record.
    public static string LogFolder(DiscRecord disc, string backupFolder)
    {
        if (string.IsNullOrEmpty(disc.RunLogFolder))
        {
            disc.RunLogFolder = DiscStore.RunLogFolder(backupFolder, DateTime.Now, disc.Name);
            DiscStore.Save(backupFolder, disc);
        }
        Directory.CreateDirectory(disc.RunLogFolder);
        return disc.RunLogFolder;
    }
}
