namespace Ebandeli.Views;

// Le déplacement au clavier dans une liste : les titres et les séparateurs sont sautés.
internal static class RowCursor
{
    // L'entrée suivante (delta = 1) ou précédente (delta = -1), sans dépasser les bords.
    // Sans sélection, la flèche du bas va à la première entrée et celle du haut à la dernière.
    public static int Step(IReadOnlyList<Row> rows, int current, int delta)
    {
        var entries = Enumerable.Range(0, rows.Count).Where(i => rows[i].IsEntry).ToList();
        if (entries.Count == 0)
            return -1;
        var position = entries.IndexOf(current);
        if (position < 0)
            return delta > 0 ? entries[0] : entries[^1];
        return entries[Math.Clamp(position + delta, 0, entries.Count - 1)];
    }

    public static int First(IReadOnlyList<Row> rows)
    {
        for (var i = 0; i < rows.Count; i++)
        {
            if (rows[i].IsEntry)
                return i;
        }
        return -1;
    }

    public static int Last(IReadOnlyList<Row> rows)
    {
        for (var i = rows.Count - 1; i >= 0; i--)
        {
            if (rows[i].IsEntry)
                return i;
        }
        return -1;
    }
}
