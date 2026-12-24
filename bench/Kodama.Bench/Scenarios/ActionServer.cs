namespace Kodama.Bench
{
    // ゴールを 1 つずつ受け付ける、移動やアームの制御の代わり. 新しいゴールは前のゴールを置き換える
    sealed class ActionServer
    {
        long id;
        long remaining;

        // 取り消されたら Failure
        Status status = Status.Failure;

        public long SendGoal(long duration)
        {
            remaining = duration;
            status = Status.Running;
            return ++id;
        }

        public Status GetStatus(long goalId) => goalId == id ? status : Status.Failure;

        public void Cancel(long goalId)
        {
            if (goalId == id && status == Status.Running) status = Status.Failure;
        }

        // 1 tick 進め、今のゴールが終わったら true
        public bool Step(bool paused)
        {
            if (status != Status.Running || paused || --remaining > 0) return false;
            status = Status.Success;
            return true;
        }
    }
}
