// ============================================================
// Ifo.cs
// ------------------------------------------------------------
// The DVD's global title table (TT_SRPT) from VIDEO_TS.IFO: one
// entry per title, with its chapter count, angles and the title set
// that holds it. The info stage checks MakeMKV's chapter count for
// each title against this table (MakeMkvInfo).
//
// From a title set's own VTS_xx_0.IFO, the cells a title plays
// (ReadTitleCells): its part-of-title table (VTS_PTT_SRPT) names the
// program chains it uses, and each chain's cell position table names
// its cells by VOB id and cell id, which are shared by every title in
// the set. Two titles playing the same cell play the same video, which
// is how a DVD's title contents are found (DiscTitles).
//
// A pure function over bytes. Nothing here opens a file, touches a
// drive or reports progress -- it is handed the IFO's contents and
// returns what they say.
//
// Offsets follow libdvdread's ifo_types.h. Do not adjust one from
// memory: fetch the source.
// ============================================================

namespace TranscodeTools;

// Thrown when the bytes are not a DVD VMG or VTS IFO, or an offset
// inside it points outside the file.
public sealed class IfoFormatException : Exception
{
    public IfoFormatException(string message) : base(message) { }
}

public sealed class IfoTitle
{
    public int Number   { get; init; }   // global title number, 1-based
    public int Angles   { get; init; }
    public int Chapters { get; init; }   // nr_of_ptts
    public int Vts      { get; init; }   // which title set holds it
    public int VtsTitle { get; init; }   // its number inside that set
}

// One cell a title plays: its VOB id and cell id within the title set,
// and its playback time in whole seconds (the cell's h:m:s; frames are
// left out).
public sealed record IfoCell(int VobId, int CellId, int Seconds);

public static class Ifo
{
    private const int    SectorSize    = 2048;
    private const string VmgMagic      = "DVDVIDEO-VMG";
    private const int    TtSrptPointer = 0xC4;   // sector of TT_SRPT in the VMG

    private const string VtsMagic          = "DVDVIDEO-VTS";
    private const int    PttSrptPointer    = 0xC8;  // sector of VTS_PTT_SRPT in the VTSI_MAT
    private const int    PgcitPointer      = 0xCC;  // sector of VTS_PGCIT
    private const int    SrptHeaderSize    = 8;     // VTS_PTT_SRPT_SIZE and PGCIT_SIZE
    private const int    PttInfoSize       = 4;     // pgcn, pgn
    private const int    PgciSrpSize       = 8;     // PGCI_SRP_SIZE; pgc_start_byte at +4
    private const int    PgcCellCount      = 0x03;  // pgc_t.nr_of_cells
    private const int    PgcCellPlayback   = 0xE8;  // pgc_t.cell_playback_offset
    private const int    PgcCellPosition   = 0xEA;  // pgc_t.cell_position_offset
    private const int    CellPlaybackSize  = 24;    // CELL_PLAYBACK_SIZE; playback_time at +4
    private const int    CellPositionSize  = 4;     // CELL_POSITION_SIZE: vob_id_nr (u16), zero, cell_nr

    // The title table of a VIDEO_TS.IFO. Throws IfoFormatException when
    // the bytes are not a VMG or the table runs past the end of the file.
    public static IReadOnlyList<IfoTitle> ReadTitles(byte[] data, string fileName)
    {
        if (data.Length < TtSrptPointer + 4)
            throw new IfoFormatException($"{fileName}: only {data.Length} bytes, too short to be an IFO");

        var magic = System.Text.Encoding.ASCII.GetString(data, 0, VmgMagic.Length);
        if (magic != VmgMagic)
            throw new IfoFormatException($"{fileName}: not a DVD VMG IFO (starts \"{magic}\")");

        long baseOff = U32(data, TtSrptPointer, fileName) * SectorSize;
        int  count   = U16(data, baseOff, fileName);

        var titles = new List<IfoTitle>(count);
        for (int i = 0; i < count; i++)
        {
            long o = baseOff + 8 + i * 12;
            titles.Add(new IfoTitle
            {
                Number   = i + 1,
                Angles   = U8(data, o + 1, fileName),
                Chapters = U16(data, o + 2, fileName),
                Vts      = U8(data, o + 6, fileName),
                VtsTitle = U8(data, o + 7, fileName),
            });
        }
        return titles;
    }

    // The cells title `vtsTitle` of a VTS_xx_0.IFO plays, in the order of
    // the program chains its parts of title use, each chain's cells in
    // order. Throws IfoFormatException when the bytes are not a VTS IFO or
    // the tables run past the end of the file.
    public static IReadOnlyList<IfoCell> ReadTitleCells(byte[] data, int vtsTitle, string fileName)
    {
        if (data.Length < PgcitPointer + 4)
            throw new IfoFormatException($"{fileName}: only {data.Length} bytes, too short to be an IFO");

        var magic = System.Text.Encoding.ASCII.GetString(data, 0, VtsMagic.Length);
        if (magic != VtsMagic)
            throw new IfoFormatException($"{fileName}: not a DVD VTS IFO (starts \"{magic}\")");

        long srpt   = U32(data, PttSrptPointer, fileName) * SectorSize;
        long pgcit  = U32(data, PgcitPointer, fileName) * SectorSize;
        int  titles = U16(data, srpt, fileName);
        if (vtsTitle < 1 || vtsTitle > titles)
            throw new IfoFormatException($"{fileName}: title {vtsTitle} is not in its part-of-title table ({titles} titles)");

        // Each title's parts start at an offset from the table's start; they
        // run to the next title's, or for the last title to the table's last
        // byte.
        long start = U32(data, srpt + SrptHeaderSize + 4 * (vtsTitle - 1), fileName);
        long end   = vtsTitle < titles
            ? U32(data, srpt + SrptHeaderSize + 4 * vtsTitle, fileName)
            : U32(data, srpt + 4, fileName) + 1;

        var chains = new List<int>();
        for (long o = start; o + PttInfoSize <= end; o += PttInfoSize)
        {
            var pgcn = U16(data, srpt + o, fileName);
            if (!chains.Contains(pgcn)) chains.Add(pgcn);
        }

        int chainCount = U16(data, pgcit, fileName);
        var cells = new List<IfoCell>();
        foreach (var pgcn in chains)
        {
            if (pgcn < 1 || pgcn > chainCount)
                throw new IfoFormatException($"{fileName}: title {vtsTitle} names program chain {pgcn}, but there are {chainCount}");

            long pgc      = pgcit + U32(data, pgcit + SrptHeaderSize + PgciSrpSize * (pgcn - 1) + 4, fileName);
            int  count    = U8(data, pgc + PgcCellCount, fileName);
            long playback = pgc + U16(data, pgc + PgcCellPlayback, fileName);
            long position = pgc + U16(data, pgc + PgcCellPosition, fileName);
            for (int c = 0; c < count; c++)
            {
                long time = playback + CellPlaybackSize * c + 4;
                cells.Add(new IfoCell(
                    VobId:   U16(data, position + CellPositionSize * c, fileName),
                    CellId:  U8(data, position + CellPositionSize * c + 3, fileName),
                    Seconds: Bcd(U8(data, time, fileName)) * 3600 +
                             Bcd(U8(data, time + 1, fileName)) * 60 +
                             Bcd(U8(data, time + 2, fileName))));
            }
        }
        return cells;
    }

    // A playback-time byte is binary-coded decimal: 0x59 is 59.
    private static int Bcd(int value) => (value >> 4) * 10 + (value & 0x0F);

    // Every read is bounds-checked, so a damaged IFO fails by name rather
    // than with an IndexOutOfRangeException.
    private static void Require(byte[] data, long offset, int length, string fileName)
    {
        if (offset < 0 || offset + length > data.Length)
            throw new IfoFormatException($"{fileName}: offset {offset} is outside the file ({data.Length} bytes)");
    }

    private static int U8(byte[] data, long o, string fileName)
    {
        Require(data, o, 1, fileName);
        return data[o];
    }

    private static int U16(byte[] data, long o, string fileName)
    {
        Require(data, o, 2, fileName);
        return (data[o] << 8) | data[o + 1];
    }

    private static long U32(byte[] data, long o, string fileName)
    {
        Require(data, o, 4, fileName);
        return ((long)data[o] << 24) | ((long)data[o + 1] << 16) | ((long)data[o + 2] << 8) | data[o + 3];
    }
}
