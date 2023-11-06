using Gurobi;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

//see http://www.gurobi.com/documentation/current/refman/

namespace VertexCover;

class VertexCover {
    static void Main(string[] args) {
        using var env = new GRBEnv();
        using var model = new GRBModel(env);

        // GRB.BINARY or GRB.INTEGER
        var A = model.AddVar(0, 1, 0, GRB.BINARY, "A");
        var B = model.AddVar(0, 1, 0, GRB.BINARY, "B");
        var C = model.AddVar(0, 1, 0, GRB.BINARY, "C");
        var D = model.AddVar(0, 1, 0, GRB.BINARY, "D");
        var E = model.AddVar(0, 1, 0, GRB.BINARY, "E");
        var F = model.AddVar(0, 1, 0, GRB.BINARY, "F");
        var G = model.AddVar(0, 1, 0, GRB.BINARY, "G");
        var H = model.AddVar(0, 1, 0, GRB.BINARY, "H");
        var I = model.AddVar(0, 1, 0, GRB.BINARY, "I");

        model.AddConstr(A + B >= 1, null);
        model.AddConstr(B + C >= 1, null);
        model.AddConstr(B + F >= 1, null);
        model.AddConstr(B + D >= 1, null);
        model.AddConstr(C + E >= 1, null);
        model.AddConstr(E + F >= 1, null);
        model.AddConstr(E + H >= 1, null);
        model.AddConstr(H + G >= 1, null);
        model.AddConstr(H + I >= 1, null);
        model.AddConstr(F + G >= 1, null);
        model.AddConstr(G + I >= 1, null);
        model.AddConstr(D + I >= 1, null);
        model.AddConstr(D + G >= 1, null);

        model.SetObjective(A + B + C + D + E + F + G + H + I, GRB.MINIMIZE);

        // pre-solve completely solves this problem
        model.Optimize();

        if (model.Status == GRB.Status.OPTIMAL)
        {
                Console.WriteLine($"A: {A.X}");
                Console.WriteLine($"B: {B.X}");
                Console.WriteLine($"C: {C.X}");
                Console.WriteLine($"D: {D.X}");
                Console.WriteLine($"E: {E.X}");
                Console.WriteLine($"F: {F.X}");
                Console.WriteLine($"G: {G.X}");
                Console.WriteLine($"H: {H.X}");
                Console.WriteLine($"I: {I.X}");
        }
    }
}