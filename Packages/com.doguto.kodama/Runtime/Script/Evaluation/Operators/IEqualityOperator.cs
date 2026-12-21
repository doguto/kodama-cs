namespace Kodama
{
    internal interface IEqualityOperator
    {
        bool Compare(bool left, bool right);
        bool Compare(string left, string right);
    }
}
