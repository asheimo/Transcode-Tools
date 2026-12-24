// ============================================================
// MplsReader.cs
// ------------------------------------------------------------
// Reads the clip list of a Blu-ray playlist (.mpls).
//
// Layout follows libbluray's bdnav/mpls_parse.c:
//   - "MPLS" + 4-char version, then at byte 8 a big-endian offset to
//     the playlist section (u32 length, 2 reserved bytes, u16 item
//     count, u16 sub-path count).
//   - Each play item: u16 length, 5-char clip name, 4-char codec
//     name, 2 bytes of flags, 1 byte STC id, u32 in time, u32 out
//     time (45 kHz ticks), ...; the next item starts 2 + length bytes
//     later. Only each item's main clip is read (no angles).
//   - User-operation masks (libbluray uo_mask.c): 64 bits, first bit
//     menu call, fourth bit time search. The playlist's mask is at
//     byte 48 (AppInfoPlayList); each play item's follows its out
//     time.
//   - After the mask: random access flag, still mode, u16 still time,
//     then, on a multi-angle item (flags bit 0x10 of the item's second
//     flags byte), u8 angle count, u8 flags and 10 bytes per extra
//     angle; then the item's STN table: u16 length, 2 reserved bytes,
//     and u8 counts of video, audio, PG and IG streams. An IG stream is
//     an HDMV menu's button layer (interactive graphics).
//
// A file that fails any check throws InvalidDataException with the
// reason; the caller rejects that one playlist and carries on.
//
// Content (features, extras) has allowed time search on every disc
// checked; bumpers, interstitials, menus and start-up items block it,
// in the playlist mask or on a play item. A playlist with an IG stream
// on any item can show buttons: a menu, or a screen asking for input
// (Picard's menus 00009/00010, Drunken Master's language screen 00002;
// measured 2026-12-08, the same as libbluray's "current IG stream").
// ============================================================

using System.Buffers.Binary;
using System.IO;
using System.Text;

namespace TranscodeTools;

// ClipLengths: each play item's length, in the order of Clips.
public sealed record MplsPlaylist(IReadOnlyList<string> Clips, TimeSpan Length, bool BlocksTimeSearch, bool HasMenuGraphics,
    IReadOnlyList<TimeSpan> ClipLengths)
{
    // How much of the playlist its main clip must make up.
    public const double MainClipShare = 0.95;

    // The clip the playlist is essentially made of, with that clip's length in it: played once, its
    // longest item, and at least MainClipShare of its length. A playlist of one clip is that clip.
    // Null when no clip qualifies. Used by the Blu-ray picks (rule (a), BluRayPicks.MatchClipPlaylists)
    // and by the info check of MakeMKV's clip rows (MakeMkvInfo.CheckClip): on STAR TREK PICARD S2 D3
    // each special feature is its clip then a 1.0 s clip 00016 (00202-00206), measured 2026-12-22.
    public (string Clip, TimeSpan Length)? MainClip()
    {
        if (Clips.Count == 0 || Length <= TimeSpan.Zero) return null;
        var longest = 0;
        for (var i = 1; i < ClipLengths.Count; i++)
            if (ClipLengths[i] > ClipLengths[longest]) longest = i;
        var clip = Clips[longest];
        if (Clips.Count(c => c == clip) != 1) return null;
        if (ClipLengths[longest].TotalSeconds / Length.TotalSeconds < MainClipShare) return null;
        return (clip, ClipLengths[longest]);
    }
}

public static class MplsReader
{
    private const byte TimeSearchBit = 0x10;
    private const int ItemFieldsRead = 23; // length, clip name, codec, flags, STC id, in, out, first mask byte
    private const byte MultiAngleBit = 0x10;
    private const int StillTimeEnd   = 34; // the item's bytes up to its still time (mask, flags, still mode)
    private const int AngleEntrySize = 10; // clip name, codec, STC id
    private const int IgCountInStn   = 7;  // length, reserved, video, audio, PG, then IG

    public static MplsPlaylist Read(string mplsPath)
    {
        var data = File.ReadAllBytes(mplsPath);
        Require(data, 0, 4, "signature");
        if (Encoding.ASCII.GetString(data, 0, 4) != "MPLS")
            throw new InvalidDataException("not an MPLS file");
        Require(data, 8, 4, "playlist offset");
        Require(data, 48, 1, "playlist mask");

        var listPos = (long)BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(8));
        Require(data, listPos, 10, "playlist header");
        var blocksTimeSearch = (data[48] & TimeSearchBit) != 0;
        var count = BinaryPrimitives.ReadUInt16BigEndian(data.AsSpan((int)listPos + 6));
        var pos = listPos + 10;
        var clips = new List<string>(count);
        var clipLengths = new List<TimeSpan>(count);
        long ticks = 0;
        var hasMenuGraphics = false;
        for (var i = 0; i < count; i++)
        {
            Require(data, pos, 2, $"play item {i} length");
            var at = (int)pos;
            var length = BinaryPrimitives.ReadUInt16BigEndian(data.AsSpan(at));
            if (2 + length < ItemFieldsRead)
                throw new InvalidDataException($"play item {i} is {2 + length} bytes, shorter than the {ItemFieldsRead} bytes read from it");
            Require(data, pos, 2 + length, $"play item {i}");

            clips.Add(Encoding.ASCII.GetString(data, at + 2, 5));
            var inTime = BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(at + 14));
            var outTime = BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(at + 18));
            if (outTime < inTime)
                throw new InvalidDataException($"play item {i} ends before it starts (in {inTime}, out {outTime})");
            ticks += outTime - inTime;
            clipLengths.Add(TimeSpan.FromSeconds((outTime - inTime) / 45000.0));
            blocksTimeSearch |= (data[at + 22] & TimeSearchBit) != 0;
            hasMenuGraphics  |= IgStreams(data, at, 2 + length, i) > 0;
            pos += 2 + length;
        }
        return new MplsPlaylist(clips, TimeSpan.FromSeconds(ticks / 45000.0), blocksTimeSearch, hasMenuGraphics, clipLengths);
    }

    // The play item's IG stream count, from its STN table. `itemSize` is the item's whole size, so
    // the table must lie inside the item.
    private static int IgStreams(byte[] data, int at, int itemSize, int index)
    {
        var stn = StillTimeEnd;
        if ((data[at + 12] & MultiAngleBit) != 0)
        {
            if (itemSize < stn + 2)
                throw new InvalidDataException($"play item {index}'s angle header runs past the item");
            stn += 2 + Math.Max(0, data[at + stn] - 1) * AngleEntrySize;
        }
        if (itemSize < stn + IgCountInStn + 1)
            throw new InvalidDataException($"play item {index}'s stream table runs past the item");
        return data[at + stn + IgCountInStn];
    }

    private static void Require(byte[] data, long offset, int count, string what)
    {
        if (offset + count > data.Length)
            throw new InvalidDataException($"{what} runs past the end of the file ({data.Length} bytes)");
    }
}
