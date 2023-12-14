using System.Diagnostics;

namespace KnapSack01;

class KnapSack01 {
    public class Item {
        public int Weight { get; set; }
        public int Value { get; set; }
    }

    static void Main(string[] args) {
        var capacity = 20;
        var items = new Item[] {
            new Item { Weight = 1, Value = 1 },
            new Item { Weight = 1, Value = 2 },
            new Item { Weight = 2, Value = 2 },
            new Item { Weight = 4, Value = 10 },
            new Item { Weight = 12, Value = 4 },
        };

        var memo = new Dictionary<int, int>();

        int MaxValueOfContainer(int currentCapacity, int currentItemIndex) {
            if (currentCapacity == 0 || currentItemIndex == -1) return 0;

            var currentItem = items[currentItemIndex];
            var valueWithItem = 0;
            // if the current item fits in the container
            if (currentCapacity >= currentItem.Weight) {
                valueWithItem = currentItem.Value +
                                MaxValueOfContainer(currentCapacity - currentItem.Weight, currentItemIndex - 1);
            }

            var valueWithoutItem = MaxValueOfContainer(currentCapacity, currentItemIndex - 1);

            var maxValue = Math.Max(valueWithItem, valueWithoutItem);
            return maxValue;
        }

        int MaxValueOfContainerMemo(int currentCapacity, int currentItemIndex) {
            if (currentCapacity == 0 || currentItemIndex == -1) return 0;
            if (memo.TryGetValue(currentCapacity, out var value)) return value;

            var currentItem = items[currentItemIndex];
            var valueWithItem = 0;
            // if the current item fits in the container
            if (currentCapacity >= currentItem.Weight) {
                valueWithItem = currentItem.Value +
                                MaxValueOfContainerMemo(currentCapacity - currentItem.Weight, currentItemIndex - 1);
            }

            var valueWithoutItem = MaxValueOfContainerMemo(currentCapacity, currentItemIndex - 1);

            var maxValue = Math.Max(valueWithItem, valueWithoutItem);
            memo[currentCapacity] = maxValue;
            return maxValue;
        }

        int MaxValueOfContainerTable(int totalCapacity) {
            // we make it larger by 1 to account for no items or no capacity
            var table = new int[items.Length + 1, totalCapacity + 1];
            for (int i = 0; i <= items.Length; i++) {
                for (int space = 0; space <= totalCapacity; space++) {
                    if (i == 0 || space == 0) {
                        table[i, space] = 0;
                        continue;
                    }

                    var currentItem = items[i - 1];
                    var valueWithItem = 0;
                    // if the current item fits in the container
                    if (space >= currentItem.Weight) {
                        valueWithItem = currentItem.Value + table[i - 1, space - currentItem.Weight];
                    }

                    var valueWithoutItem = table[i - 1, space]; // value from row above

                    table[i, space] = Math.Max(valueWithItem, valueWithoutItem);
                }
            }

            return table[items.Length, totalCapacity];
        }

        Console.WriteLine("KnapSack 0/1");
        Console.WriteLine("------------");
        Console.WriteLine($"MaxValueOfContainer({capacity}) = {MaxValueOfContainer(capacity, items.Length - 1)}");
        Console.WriteLine(
            $"MaxValueOfContainerMemo({capacity}) = {MaxValueOfContainerMemo(capacity, items.Length - 1)}");
        Console.WriteLine($"MaxValueOfContainerTable({capacity}) = {MaxValueOfContainerTable(capacity)}");
    }
}