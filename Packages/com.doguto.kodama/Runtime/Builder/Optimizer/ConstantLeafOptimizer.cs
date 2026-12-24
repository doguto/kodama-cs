namespace Kodama
{
    // AlwaysSuccess・AlwaysFailure を定数にする
    internal static class ConstantLeafOptimizer
    {
        public static IrNode Optimize(IrNode node)
        {
            if (!(node is IrAction action)) return node;
            if (action.Type == "AlwaysSuccess") return new IrConstant(action.Name, action.Location, Status.Success);
            if (action.Type == "AlwaysFailure") return new IrConstant(action.Name, action.Location, Status.Failure);
            return node;
        }
    }
}
