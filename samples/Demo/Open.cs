// A subclass that another class may extend and that answers IEnumerable<int> itself, so it is walked through it.
class Open(IEnumerable<int> items) : List<int>(items), IEnumerable<int>
{
    IEnumerator<int> IEnumerable<int>.GetEnumerator() => base.GetEnumerator();
}
