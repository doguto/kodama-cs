namespace Kodama.Tests
{
    sealed class FuzzAction : ActionNode
    {
        internal static readonly PortSchema[] KodamaPorts = { PortSchema.In<int>("id"), PortSchema.In<string>("pattern") };

        In<int> id;
        In<string> pattern;
        FuzzRecorder recorder;
        int step;

        protected override void Bind(in PortBinder portBinder, InjectTable injectTable)
        {
            id = portBinder.In<int>(0);
            pattern = portBinder.In<string>(1);
            recorder = injectTable.Require<FuzzRecorder>("FuzzAction", "recorder");
        }

        protected override void OnStart() => recorder.Log.Append($"s{id.Value} ");

        protected override Status OnTick() => recorder.Tick(id.Value, pattern.Value, ref step);

        protected override void OnHalt()
        {
            recorder.Log.Append($"h{id.Value} ");
            step = 0;
        }
    }

    sealed class FuzzSyncAction : SyncActionNode
    {
        internal static readonly PortSchema[] KodamaPorts = { PortSchema.In<int>("id"), PortSchema.In<string>("pattern") };

        In<int> id;
        In<string> pattern;
        FuzzRecorder recorder;
        int step;

        protected override void Bind(in PortBinder portBinder, InjectTable injectTable)
        {
            id = portBinder.In<int>(0);
            pattern = portBinder.In<string>(1);
            recorder = injectTable.Require<FuzzRecorder>("FuzzSyncAction", "recorder");
        }

        public override NodeResult Tick() => (NodeResult)recorder.Tick(id.Value, pattern.Value, ref step);
    }

    sealed class FuzzWriter : ActionNode
    {
        internal static readonly PortSchema[] KodamaPorts = { PortSchema.Out<int>("out") };

        Out<int> output;
        FuzzRecorder recorder;

        protected override void Bind(in PortBinder portBinder, InjectTable injectTable)
        {
            output = portBinder.Out<int>(0);
            recorder = injectTable.Require<FuzzRecorder>("FuzzWriter", "recorder");
        }

        protected override Status OnTick()
        {
            output.Set(recorder.GetNextValue());
            return Status.Success;
        }
    }

    sealed class FuzzGuard : ScriptFunction
    {
        internal static readonly PortSchema[] KodamaPorts = { PortSchema.In<int>("x") };

        In<int> x;
        FuzzRecorder recorder;

        protected override void Bind(in PortBinder portBinder, InjectTable injectTable)
        {
            x = portBinder.In<int>(0);
            recorder = injectTable.Require<FuzzRecorder>("FuzzGuard", "recorder");
        }

        public override bool Evaluate() => recorder.Guard(x.Value);
    }
}
