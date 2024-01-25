//code by george.rowlands@students.fhnw.ch

using System.Globalization;
using System.Text;

class Rat {
    static readonly IEnumerator<string> inp = File.ReadLines("rat.in").SelectMany(line => line.Split(' '))
        .GetEnumerator();

    static string Next() {
        if (!inp.MoveNext()) throw new Exception();
        return inp.Current;
    }

    static void Main() {
        Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
        using var outp = new StreamWriter("rat.out");

        var numNodes = ushort.Parse(Next());
        var numEdges = int.Parse(Next());
        var numQueries = int.Parse(Next());

        // we make it 1 bigger because input is 1-indexed
        var groups = new ushort[numNodes + 1];
        var groupContent = new HashSet<ushort>[numNodes + 1];
        for (var i = 1; i <= numNodes; i++) {
            groupContent[i] = new HashSet<ushort>();
        }

        for (var i = 0; i < numEdges; i++) {
            var from = ushort.Parse(Next());
            var to = ushort.Parse(Next());

            if (from == to) continue;

            var groupFrom = groups[from];
            var groupTo = groups[to];

            // not in a group yet
            if (groupFrom == 0 && groupTo == 0) {
                groups[from] = from;
                groups[to] = from;
                groupContent[from].Add(from);
                groupContent[from].Add(to);
            }
            // already in same group
            else if (groupFrom == groupTo) {
                continue;
            }
            // one is in a group, the other is not
            else if (groupFrom == 0) {
                groups[from] = groupTo;
                groupContent[groupTo].Add(from);
            }
            else if (groups[to] == 0) {
                groups[to] = groupFrom;
                groupContent[groupFrom].Add(to);
            }
            // both are in a group, so merge the groups
            else {
                var newGroup = groupContent[groupFrom].Count > groupContent[groupTo].Count ? groupFrom : groupTo;
                var otherGroup = newGroup == groupFrom ? groupTo : groupFrom;
                groups[from] = newGroup;
                groups[to] = newGroup;

                foreach (var node in groupContent[otherGroup]) {
                    groups[node] = newGroup;
                }

                groupContent[newGroup].UnionWith(groupContent[otherGroup]);
                groupContent[otherGroup].Clear();
            }
        }

        var output = new StringBuilder();
        for (var i = 0; i < numQueries; i++) {
            var from = ushort.Parse(Next());
            var to = ushort.Parse(Next());

            if (from == to || (groups[from] == groups[to] && groups[from] != 0)) {
                output.AppendLine("Y");
            }
            else {
                output.AppendLine("N");
            }
        }
#if DEBUG
        Console.WriteLine(output.ToString());
#endif
        outp.Write(output.ToString());
    }
}