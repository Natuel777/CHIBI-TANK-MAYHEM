using System.Collections.Generic;
using System.Linq;

public class ActionPlan
{
    public AgentGoal Goal {get;}
    public Stack<AgentAction> Actions {get;}
    public float TotalCost {get; set;}

    public ActionPlan(AgentGoal goal, Stack<AgentAction> actions, float totalCost)
    {
        Goal = goal;
        Actions = actions;
        TotalCost = totalCost;
    }
}

public interface IGoapPlanner
{
    ActionPlan Plan(GoapAgent agent, HashSet<AgentGoal> goals, AgentGoal mostRecentGoal);
}

public class GoapPlanner : IGoapPlanner
{
    public ActionPlan Plan(GoapAgent agent, HashSet<AgentGoal> goals, AgentGoal mostRecentGoal)
    {
        // Usamos Linq para convertir Hashset a List y ordenarlos por prioridad.
        List<AgentGoal> sortedGoals = goals
                                .Where(g => g.DesiredEffects.Any(b => !b.Evaluate()))
                                .OrderByDescending(g => g == mostRecentGoal ? g.priority - 0.01f : g.priority)
                                .ToList();

        foreach(AgentGoal goal in sortedGoals)
        {
            GoapNode goalNode = new GoapNode(null, null, goal.DesiredEffects, 0f);

            // Si podemos encontrar un Plan, return it
            if(FindPath(goalnode, agent.actions))
            {
                if(goalnode.IsNodeDead)
                {
                    // Si el nodo está muerto, significa que no hay acciones que puedan cumplir con las creencias requeridas.
                    continue;
                }

                Stack<AgentAction> actionStack = new Stack<AgentAction>();

                while(goalnode.Children.Count > 0)
                {
                    GoapNode cheapestChild = goalnode.Children.OrderBy(c => c.Cost).First();
                    goanode = cheapestChild;
                    actionStack.Push(cheapestChild.ActionThatIRepresent);
                }

                return new ActionPlan(goal, actionStack, goalnode.Cost);
            }
        }

        #if UNITY_EDITOR
        Debug.LogWarning("No se pudo encontrar un plan para ningún objetivo.");
        #endif
        return null;
    }

    //Método recursivo para construir el árbol de planificación de acciones..
    private bool FindPath(GoapNode parent, HashSet<AgentAction> actions)
    {
        foreach(AgentAction action in actions)
        {
            HashSet<AgentBeliefs> requiredBeliefs = new HashSet<AgentBeliefs>(action.RequiredBeliefs);
            // Removemos toda acción cuya condición ya se cumpla, ya que no necesitamos cumplirla de nuevo.
            requiredBeliefs.RemoveWhere(b => b.Evaluate());

            if(requiredBeliefs.Count == 0)
            {
                // Si no hay creencias requeridas, significa que hemos encontrado un plan.
                return true;
            }

            if(action.Effects.Any(e => requiredBeliefs.Contains(e)))
            {
                HashSet<AgentBeliefs> newRequiredBeliefs = new HashSet<AgentBeliefs>(requiredBeliefs);
                // Removemos las creencias que ya se cumplen con los efectos de la acción que vamos a ejecutar.
                newRequiredBeliefs.ExceptWith(action.Effects);
                // Agregamos las precondiciones de la acción a las creencias requeridas para las siguientes recursiones.
                newRequiredBeliefs.UnionWith(action.Preconditions);

                // Si se va a usar una acción más de una vez, la colección de acciones sigue igual.
                // Si no, se remueve la acción de la colección para que no se use más de una vez.
                //HashSet<AgentAction> remainingActions = new HashSet<AgentAction>(actions);
                //remainingActions.Remove(action);

                GoapNode newNode = new GoapNode(parent, action, newRequiredBeliefs, parent.Cost + action.Cost);

                // Aplicamos la recursión para investigar nuevos nodos y armar un plan.
                if(FindPath(newNode, actions))
                {
                    parent.Children.Add(newNode);
                    newRequiredBeliefs.ExceptWith(newNode.ActionThatIRepresent.Preconditions);
                }

                if(newRequiredBeliefs.Count == 0)
                {
                    return true;
                }
            }
        }

        return false;
    }
}

// Un paso en el plan de acción.
public class GoapNode
{
    public GoapNode Parent {get;}
    public GoapAction ActionThatIRepresent {get;}
    public HashSet<AgentBeliefs> RequiredBeliefs {get;}
    public List<GoapNode> Children {get;}
    public float Cost {get;}
    public bool isNodeDead => Children.Count == 0 && ActionThatIRepresent == null;

    public GoapNode(GoapNode parent, GoapAction actionThatIRepresent, HashSet<AgentBeliefs> requiredBeliefs, float cost)
    {
        Parent = parent;
        ActionThatIRepresent = actionThatIRepresent;
        RequiredBeliefs = requiredBeliefs;
        Cost = cost;
        Children = new List<GoapNode>();
    }

}