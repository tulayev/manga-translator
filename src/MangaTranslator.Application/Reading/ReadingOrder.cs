using MangaTranslator.Application.Imaging;

namespace MangaTranslator.Application.Reading;

/// <summary>Estimates in which order the texts of a page are read.</summary>
public static class ReadingOrder
{
    /// <summary>Sorts in rows from top to bottom. An item joins a row when its centre lies beside the row's first item.</summary>
    public static IReadOnlyList<T> Sort<T>(IEnumerable<T> items, Func<T, PixelBox> getBox, bool isRightToLeft)
    {
        var rows = new List<List<T>>();
        foreach (var item in items.OrderBy(item => getBox(item).Y).ThenBy(item => getBox(item).X))
        {
            var row = rows.LastOrDefault();
            if (row is not null && getBox(item).CenterY < getBox(row[0]).Bottom)
            {
                row.Add(item);
            }
            else
            {
                rows.Add([item]);
            }
        }

        return [.. rows.SelectMany(row => isRightToLeft
            ? row.OrderByDescending(item => getBox(item).CenterX)
            : row.OrderBy(item => getBox(item).CenterX))];
    }
}
