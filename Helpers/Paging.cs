namespace Ketemu.Helpers;

/// <summary>Page numbers for lists. Pages start at 1.</summary>
public class Paging
{
    public Paging(int? page, int size, long total)
    {
        Size = size;
        Total = total;
        Page = Math.Clamp(page ?? 1, 1, Pages);
    }

    public int Page { get; }
    public int Size { get; }
    public long Total { get; }
    public int Pages => (int)Math.Max(1, (Total + Size - 1) / Size);
    public int Offset => (Page - 1) * Size;
    public bool HasPrev => Page > 1;
    public bool HasNext => Page < Pages;
}
