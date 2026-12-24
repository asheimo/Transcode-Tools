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
// is how a DVD's title contents are found (DiscTitles). Each cell also
// has its chapter, exact length, size on the disc and whether the disc
// jumps away after it, which is how the chapters MakeMKV leaves out of a
// title are found (DvdParts).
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
// left out). Length is the same time with its frames. Chapter is the
// title's chapter it is in, 0 when it comes before the first one. Bytes is
// its size on the disc. Angle: it is one of several angles. Leaves: its
// own command always sends the disc out of the title once it has played.
// Chain: which of the title's program chains it is in, from 1, in the order
// its chapters use them; most titles have one.
public sealed record IfoCell(
    int VobId, int CellId, int Seconds, double Length, int Chapter, long Bytes, bool Angle, bool Leaves, int Chain);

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
    private const int    PgcProgramCount   = 0x02;  // pgc_t.nr_of_programs
    private const int    PgcCellCount      = 0x03;  // pgc_t.nr_of_cells
    private const int    PgcCommands       = 0xE4;  // pgc_t.command_tbl_offset, 0 when there is none
    private const int    PgcProgramMap     = 0xE6;  // pgc_t.program_map_offset: each program's first cell
    private const int    PgcCellPlayback   = 0xE8;  // pgc_t.cell_playback_offset
    private const int    PgcCellPosition   = 0xEA;  // pgc_t.cell_position_offset
    private const int    CellPlaybackSize  = 24;    // CELL_PLAYBACK_SIZE
    private const int    CellCommandNumber = 3;     // cell_playback_t.cell_cmd_nr, 0 when it has none
    private const int    CellTime          = 4;     // cell_playback_t.playback_time
    private const int    CellFirstSector   = 8;     // cell_playback_t.first_sector
    private const int    CellLastSector    = 20;    // cell_playback_t.last_sector
    private const int    CellPositionSize  = 4;     // CELL_POSITION_SIZE: vob_id_nr (u16), zero, cell_nr
    private const int    CommandHeaderSize = 8;     // PGC_COMMAND_TBL_SIZE: how many pre, post and cell commands
    private const int    CommandSize       = 8;     // COMMAND_DATA_SIZE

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

        // Each part (chapter) is a program of a chain.
        var parts = new List<(int Chain, int Program)>();
        for (long o = start; o + PttInfoSize <= end; o += PttInfoSize)
            parts.Add((U16(data, srpt + o, fileName), U16(data, srpt + o + 2, fileName)));

        int chainCount = U16(data, pgcit, fileName);
        var cells = new List<IfoCell>();
        foreach (var (index, pgcn) in parts.Select(p => p.Chain).Distinct().Index())
        {
            if (pgcn < 1 || pgcn > chainCount)
                throw new IfoFormatException($"{fileName}: title {vtsTitle} names program chain {pgcn}, but there are {chainCount}");

            long pgc      = pgcit + U32(data, pgcit + SrptHeaderSize + PgciSrpSize * (pgcn - 1) + 4, fileName);
            int  count    = U8(data, pgc + PgcCellCount, fileName);
            long playback = pgc + U16(data, pgc + PgcCellPlayback, fileName);
            long position = pgc + U16(data, pgc + PgcCellPosition, fileName);
            var  chapters = ChapterStarts(data, pgc, pgcn, parts, fileName);
            int  chapter  = 0;
            for (int c = 0; c < count; c++)
            {
                long cell = playback + CellPlaybackSize * c;
                long time = cell + CellTime;
                chapter = chapters.GetValueOrDefault(c + 1, chapter);
                int seconds = Bcd(U8(data, time, fileName)) * 3600 +
                              Bcd(U8(data, time + 1, fileName)) * 60 +
                              Bcd(U8(data, time + 2, fileName));
                cells.Add(new IfoCell(
                    VobId:   U16(data, position + CellPositionSize * c, fileName),
                    CellId:  U8(data, position + CellPositionSize * c + 3, fileName),
                    Seconds: seconds,
                    Length:  seconds + FrameTime(U8(data, time + 3, fileName)),
                    Chapter: chapter,
                    Bytes:   (U32(data, cell + CellLastSector, fileName) - U32(data, cell + CellFirstSector, fileName) + 1) * SectorSize,
                    Angle:   ((U8(data, cell, fileName) >> 4) & 3) == 1,   // block_type: an angle block
                    Leaves:  LeavesTitle(data, pgc, U8(data, cell + CellCommandNumber, fileName), fileName),
                    Chain:   index + 1));
            }
        }
        return cells;
    }

    // The first cell of each of the title's chapters that is in chain
    // `pgcn`, cell -> chapter, both from 1. A chapter naming a program the
    // chain doesn't have is left out.
    private static Dictionary<int, int> ChapterStarts(
        byte[] data, long pgc, int pgcn, List<(int Chain, int Program)> parts, string fileName)
    {
        var  starts   = new Dictionary<int, int>();
        int  programs = U8(data, pgc + PgcProgramCount, fileName);
        long map      = pgc + U16(data, pgc + PgcProgramMap, fileName);
        for (int p = 0; p < parts.Count; p++)
            if (parts[p].Chain == pgcn && parts[p].Program >= 1 && parts[p].Program <= programs)
                starts.TryAdd(U8(data, map + parts[p].Program - 1, fileName), p + 1);
        return starts;
    }

    // Whether cell command `number` (0 for none) always sends the disc out of
    // the program chain it is in: a jump or call, or a link to another chain,
    // with nothing it depends on. The other links stay in the chain. From
    // libdvdnav's decoder (eval_command): a command's top three bits are its
    // type, 1 for a link or a jump, with the next bit set for a jump; bits 4-6
    // of its second byte are what it compares, 0 for nothing, and bits 0-3
    // which link or jump it is, 0 for none.
    private static bool LeavesTitle(byte[] data, long pgc, int number, string fileName)
    {
        int table = U16(data, pgc + PgcCommands, fileName);
        if (number == 0 || table == 0) return false;

        long header = pgc + table;
        int  before = U16(data, header, fileName) + U16(data, header + 2, fileName);   // pre and post commands
        if (number > U16(data, header + 4, fileName)) return false;

        long command = header + CommandHeaderSize + CommandSize * (before + number - 1);
        int  first   = U8(data, command, fileName);
        int  second  = U8(data, command + 1, fileName);
        const int linkOrJump = 1, linkToChain = 4;
        if (first >> 5 != linkOrJump || ((second >> 4) & 7) != 0) return false;

        var isJump = ((first >> 4) & 1) == 1;
        return isJump ? (second & 0x0F) != 0 : (second & 0x0F) == linkToChain;
    }

    // The frames byte of a playback time: the top two bits are the frame
    // rate (3 is 30 a second, 1 is 25), the rest the frames, in BCD.
    private static double FrameTime(int value) =>
        Bcd(value & 0x3F) / (value >> 6 == 3 ? 30.0 : 25.0);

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
