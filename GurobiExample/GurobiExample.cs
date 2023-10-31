using Gurobi;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

//see http://www.gurobi.com/documentation/current/refman/

namespace GurobiExample;

class GurobiExample {
    static void Main(string[] args) {
        using var env = new GRBEnv();
        using var model = new GRBModel(env);

//change gurobi parameters, if desired
//model.GetEnv().Method = 2;

//add variables
        var potatoes = model.AddVar(0, GRB.INFINITY, 0, GRB.CONTINUOUS, null);
        var cotton = model.AddVar(0, 60, 0, GRB.CONTINUOUS, null);

//no more than 150 acres
        model.AddConstr(potatoes + cotton <= 150, null);

//no more than 3000ML
        var sum = new GRBLinExpr();
        sum.Add(30 * cotton);
        sum.Add(15 * potatoes);
        model.AddConstr(sum <= 3000, null);
//the above is equivalent to model.AddConstr(30 * cotton + 15 * potatoes <= 3000, null);

//maximize profit
        model.SetObjective(cotton * 207 + potatoes * 200, GRB.MAXIMIZE);

//model.Write("farmer.mps");

        model.Optimize();

//output result
        if (model.Status == GRB.Status.OPTIMAL)
            Console.WriteLine($"{potatoes.X} acres potatoes, {cotton.X} acres cotton");
    }
}