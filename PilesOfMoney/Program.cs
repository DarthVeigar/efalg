class Wine {
    public static int[] piles = new int[] { 3, 1, 4, 1, 5, 9, 2, 6 };
    public static int[] memo = new int[piles.Length];

    static void Main() {
        var max = MaxMoney(0);
        Console.WriteLine(max);
    }
    
    private static int MaxMoney(int firstAllowedPiles) {
        if (firstAllowedPiles >= piles.Length) {
            return 0;
        }

        if (memo[firstAllowedPiles] != 0) {
            return memo[firstAllowedPiles];
        }

        var max = Math.Max(
            // take the curent pile
            MaxMoney(firstAllowedPiles + 2) + piles[firstAllowedPiles],
            // don't take the current pile
            MaxMoney(firstAllowedPiles + 1)
        );
        memo[firstAllowedPiles] = max;
        return max;
    }
}