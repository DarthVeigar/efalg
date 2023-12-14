namespace LongestCommonSubseq;

class LCS {
    public static string textA = "stone";
    public static string textB = "longest";

    static void Main(string[] args) {
        var lcsLength = LongestCommonSubsequenceLength(0, 0);
        Console.WriteLine($"LongestCommonSubsequence({textA}, {textB}) = {lcsLength}");
        var lcsString = LongestCommonSubsequenceString(0, 0);
        Console.WriteLine($"LongestCommonSubsequence({textA}, {textB}) = {lcsString}");

        var memo = new int[textA.Length, textB.Length];
        for (int i = 0; i < textA.Length; i++) {
            for (int j = 0; j < textB.Length; j++) {
                memo[i, j] = -1;
            }
        }

        var lcsLengthMemo = LongestCommonSubsequenceLengthMemo(0, 0, memo);
        Console.WriteLine($"LongestCommonSubsequenceMemo({textA}, {textB}) = {lcsLengthMemo}");
        var (lcsLengthTable, lcsStringTable) = LongestCommonSubsequenceLengthTable();
        Console.WriteLine($"LongestCommonSubsequenceTable({textA}, {textB}) = {lcsLengthTable}, {lcsStringTable}");
    }

    private static (int, string) LongestCommonSubsequenceLengthTable() {
        var table = new int[textA.Length + 1, textB.Length + 1];
        for (int i = 0; i <= textA.Length; i++) {
            for (int j = 0; j <= textB.Length; j++) {
                if (i == 0 || j == 0) {
                    table[i, j] = 0;
                }
                else if (textA[i - 1] == textB[j - 1]) {
                    // if the characters match, add 1 to the top left diagonal
                    table[i, j] = 1 + table[i - 1, j - 1];
                }
                else {
                    // if the characters don't match, take the max of the left and above
                    table[i, j] = Math.Max(table[i - 1, j], table[i, j - 1]);
                }
            }
        }

        // we can build the LCS string from the table by travelling from the bottom right to the top left
        // if the characters match, add the character to the LCS string and move diagonally
        // if the characters don't match, move to the left
        var lcsString = "";
        var y = textA.Length;
        var x = textB.Length;
        while (y > 0 && x > 0) {
            if (textA[y - 1] == textB[x - 1]) {
                lcsString = textA[y - 1] + lcsString;
                y--;
                x--;
            }
            else {
                x--;
            }
        }

        return (table[textA.Length, textB.Length], lcsString);
    }

    private static int LongestCommonSubsequenceLengthMemo(int aPointer, int bPointer, int[,] memo) {
        var result = 0;
        // both reached the end
        if (aPointer == textA.Length || bPointer == textB.Length) return 0;

        if (memo[aPointer, bPointer] != -1) return memo[aPointer, bPointer];

        // if the characters match, add 1 to the result and move both pointers
        if (textA[aPointer] == textB[bPointer]) {
            result = 1 + LongestCommonSubsequenceLengthMemo(aPointer + 1, bPointer + 1, memo);
            memo[aPointer, bPointer] = result;
            return result;
        }

        // if the characters don't match, move one pointer and try again
        result = Math.Max(
            LongestCommonSubsequenceLengthMemo(aPointer + 1, bPointer, memo),
            LongestCommonSubsequenceLengthMemo(aPointer, bPointer + 1, memo)
        );
        memo[aPointer, bPointer] = result;
        return result;
    }

    private static int LongestCommonSubsequenceLength(int aPointer, int bPointer) {
        // both reached the end
        if (aPointer == textA.Length || bPointer == textB.Length) return 0;

        // if the characters match, add 1 to the result and move both pointers
        if (textA[aPointer] == textB[bPointer]) {
            return 1 + LongestCommonSubsequenceLength(aPointer + 1, bPointer + 1);
        }

        // if the characters don't match, move one pointer and try again
        return Math.Max(
            LongestCommonSubsequenceLength(aPointer + 1, bPointer),
            LongestCommonSubsequenceLength(aPointer, bPointer + 1)
        );
    }

    private static string LongestCommonSubsequenceString(int aPointer, int bPointer) {
        if (aPointer == textA.Length || bPointer == textB.Length) {
            return ""; // Base case: reached the end of one of the strings
        }

        if (textA[aPointer] == textB[bPointer]) {
            // If characters match, include the current character in the LCS
            return textA[aPointer] + LongestCommonSubsequenceString(aPointer + 1, bPointer + 1);
        }

        // If characters don't match, explore both possibilities and choose the longer one
        string lcs1 = LongestCommonSubsequenceString(aPointer + 1, bPointer);
        string lcs2 = LongestCommonSubsequenceString(aPointer, bPointer + 1);

        return (lcs1.Length > lcs2.Length) ? lcs1 : lcs2;
    }
}