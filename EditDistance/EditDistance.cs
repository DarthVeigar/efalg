namespace EditDistance;

class EditDistance {
// this is officially known as the Levenshtein distance

    static void Main() {
        var sourceString = "benyam";
        var source = sourceString.ToCharArray();
        var targetString = "ephrem";
        var target = targetString.ToCharArray();
        
        int EditDistance(int sourceIndex, int targetIndex) {
            // if we have reached the end of the source string, we need to insert the rest of the target string
            if (sourceIndex == source.Length) {
                var remainingCharacters = target.Length - targetIndex;
                return remainingCharacters;
            }
            // if we have reached the end of the target string, we need to delete the rest of the source string
            if (targetIndex == target.Length) {
                var remainingCharacters = source.Length - sourceIndex;
                return remainingCharacters;
            }
           
            // if they are the same character, the edit distance is the same as if they weren't there
            if (source[sourceIndex] == target[targetIndex]) {
                return EditDistance(sourceIndex + 1, targetIndex + 1);
            }
            // if they are different we need to perform all three operations and take the minimum
            else {
                // we move the source index because we are deleting the current character
                var delete = 1 + EditDistance(sourceIndex + 1, targetIndex);
                // we move the target index because we are inserting the current character and can think of it as
                // now being the same as the current character in the source string
                var insert = 1 + EditDistance(sourceIndex, targetIndex + 1);
                // we move both indices because we are replacing the current character
                var replace = 1 + EditDistance(sourceIndex + 1, targetIndex + 1);
                return Math.Min(delete, Math.Min(insert, replace));
            }
        }
        
        var memo = new int[source.Length, target.Length];
        for (var y = 0; y < source.Length; y++) {
            for (var x = 0; x < target.Length; x++) {
                memo[y, x] = -1;
            }
        }
        int EditDistanceMemo(int sourceIndex, int targetIndex) {
            if (sourceIndex == source.Length) {
                var remainingCharacters = target.Length - targetIndex;
                return remainingCharacters;
            }
            if (targetIndex == target.Length) {
                var remainingCharacters = source.Length - sourceIndex;
                return remainingCharacters;
            }
            
            if (memo[sourceIndex, targetIndex] != -1) {
                return memo[sourceIndex, targetIndex];
            }
            
            if (source[sourceIndex] == target[targetIndex]) {
                memo[sourceIndex, targetIndex] = EditDistanceMemo(sourceIndex + 1, targetIndex + 1);
            }
            else {
                var delete = 1 + EditDistance(sourceIndex + 1, targetIndex);
                var insert = 1 + EditDistance(sourceIndex, targetIndex + 1);
                var replace = 1 + EditDistance(sourceIndex + 1, targetIndex + 1);
                memo[sourceIndex, targetIndex] = Math.Min(delete, Math.Min(insert, replace));
            }
            return memo[sourceIndex, targetIndex];
        }
        
        int EditDistanceTable() {
            // the table is one bigger than the strings because the first row and column are for the empty string
            var table = new int[target.Length + 1, source.Length + 1];
            
            // the idea is that at table[y, x] is the edit distance of the substrings textA[0..x] and textB[0..y]
            for (var y = 0; y <= target.Length; y++) {
                for (var x = 0; x <= source.Length; x++) {
                    // if one of the strings is empty, the edit distance is the length of the other string
                    // because you have to insert/delete all the characters
                    if (y == 0) {
                        table[y, x] = x;
                    }
                    else if (x == 0) {
                        table[y, x] = y;
                    }
                    
                    // if the characters match, the edit distance is the same as if they weren't there
                    // the diagonal value is the edit distance of the strings without the current characters
                    else if (source[x - 1] == target[y - 1]) {
                        table[y, x] = table[y - 1, x - 1];
                    }
                    // if the characters don't match, we add 1 to the minimum of the three adjacent values
                    // we add the 1 because we have to perform an operation
                    // the value to the left is if we would delete the current character from the source string
                    // the value above is if we would insert the current character into the source string
                    // the diagonal value is if we would replace the current character in the source string
                    else {
                        table[y, x] = 1 + Math.Min(
                            table[y - 1, x - 1],
                            Math.Min(
                                table[y - 1, x],
                                table[y, x - 1]
                            )
                        );
                    }
                }
            }
            
            return table[target.Length, source.Length];
        }
        
        var editDistance = EditDistance(0,0);
        Console.WriteLine($"EditDistance({sourceString}, {targetString}) = {editDistance}");
        var editDistanceMemo = EditDistanceMemo(0,0);
        Console.WriteLine($"EditDistanceMemo({sourceString}, {targetString}) = {editDistanceMemo}");
        var editDistanceTable = EditDistanceTable();
        Console.WriteLine($"EditDistanceTable({sourceString}, {targetString}) = {editDistanceTable}");
    }

}