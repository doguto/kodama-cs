namespace Kodama
{
    // Template が持つ. Instantiate のとき、その個体のスロットを結んだ評価の木を作る
    internal delegate T ScriptFactory<out T>(Slot[] slots, InjectTable injectTable, Context context);
}
