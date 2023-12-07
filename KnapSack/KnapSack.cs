namespace KnapSack;

class KnapSack {
    public class Item {
        public int Weight { get; set; }
        public int Value { get; set; }
    }

    public static Item[] items = new Item[] {
        new Item { Weight = 1, Value = 1 },
        new Item { Weight = 1, Value = 2 },
        new Item { Weight = 2, Value = 2 },
        new Item { Weight = 4, Value = 10 },
        new Item { Weight = 12, Value = 4 },
    };

    public static int capacity = 15;

    static void Main(string[] args) {
        Console.WriteLine("0/1 Solution: 15");
        Console.WriteLine("0/N Solution: 36");
        Console.WriteLine("0/2 Bounded Solution: 29");
        var maxValue = MaxValueBinaryRecursive(0, capacity);
        Console.WriteLine($"0/1 Max value recursive: {maxValue}");
        maxValue = MaxValueUnboundedRecursive(0, capacity);
        Console.WriteLine($"0/N Max value recursive: {maxValue}");
        maxValue = MaxValueBoundedRecursive(2, 0, capacity);
        Console.WriteLine($"0/2 Bounded Max value recursive: {maxValue}");
    }

    private static int MaxValueBinaryRecursive(int currentItem, int remainingCapacity) {
        if (remainingCapacity == 0 || currentItem >= items.Length) {
            return 0;
        }

        var item = items[currentItem];
        var withTakingItem = 0;
        // can we take the item?
        if (item.Weight <= remainingCapacity) {
            withTakingItem += MaxValueBinaryRecursive(currentItem + 1, remainingCapacity - item.Weight) + item.Value;
        }

        var withoutTakingItem = MaxValueBinaryRecursive(currentItem + 1, remainingCapacity);
        return Math.Max(withTakingItem, withoutTakingItem);
    }

    private static int MaxValueUnboundedRecursive(int currentItem, int remainingCapacity) {
        if (remainingCapacity == 0 || currentItem >= items.Length) {
            return 0;
        }

        var item = items[currentItem];
        var withTakingItem = 0;
        // can we take the item?
        if (item.Weight <= remainingCapacity) {
            // we can take the item multiple times so we do not increment currentItem
            withTakingItem += MaxValueUnboundedRecursive(currentItem, remainingCapacity - item.Weight) + item.Value;
        }

        var withoutTakingItem = MaxValueUnboundedRecursive(currentItem + 1, remainingCapacity);
        return Math.Max(withTakingItem, withoutTakingItem);
    }

    private static int MaxValueBoundedRecursive(int bound, int currentItem, int remainingCapacity, int timesTaken = 0) {
        if (remainingCapacity == 0 || currentItem >= items.Length) {
            return 0;
        }

        var item = items[currentItem];
        var withTakingItem = 0;
        // can we take the item? Can only take it bound times
        if (timesTaken < bound && item.Weight <= remainingCapacity) {
            // we can take the item multiple times so we do not increment currentItem, we do increment timesTaken 
            // because we are taking the item
            withTakingItem += MaxValueBoundedRecursive(bound, currentItem, remainingCapacity - item.Weight, timesTaken + 1) +
                              item.Value;
        }

        var withoutTakingItem = MaxValueBoundedRecursive(bound, currentItem + 1, remainingCapacity);
        return Math.Max(withTakingItem, withoutTakingItem);
    }
}