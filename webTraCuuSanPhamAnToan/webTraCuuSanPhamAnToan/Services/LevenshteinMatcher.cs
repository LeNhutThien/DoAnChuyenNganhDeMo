namespace webTraCuuSanPhamAnToan.Services;

public static class LevenshteinMatcher
{
    public static int Distance(string left, string right, int maxDistance = int.MaxValue)
    {
        var lengthDiff = Math.Abs(left.Length - right.Length);
        if (lengthDiff > maxDistance) return lengthDiff;
        if (left.Length == 0) return right.Length;
        if (right.Length == 0) return left.Length;

        var previous = Enumerable.Range(0, right.Length + 1).ToArray();
        var current = new int[right.Length + 1];
        for (var i = 1; i <= left.Length; i++)
        {
            current[0] = i;
            for (var j = 1; j <= right.Length; j++)
            {
                var cost = left[i - 1] == right[j - 1] ? 0 : 1;
                current[j] = Math.Min(Math.Min(current[j - 1] + 1, previous[j] + 1), previous[j - 1] + cost);
            }

            (previous, current) = (current, previous);
        }

        return previous[right.Length];
    }
}
