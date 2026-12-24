using System.Collections.Generic;

namespace Kodama.Tests
{
    // 受け取った値を log に残し、数を返す
    [KodamaNode("GeneratedAction")]
    sealed partial class GeneratedAction : SyncActionNode
    {
        [Port] In<string> text;
        [Port] In<int> number = 3;
        [Port] Out<int> result;
        [KodamaInject] List<string> log;

        public override NodeResult Tick()
        {
            log.Add(text.Value);
            result.Set(number.Value);
            return Done(Status.Success);
        }
    }
}
