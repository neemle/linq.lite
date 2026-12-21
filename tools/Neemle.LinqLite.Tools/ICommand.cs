namespace Neemle.LinqLite.Tools;

internal interface ICommand
{
    string Name { get; }

    int Run(string[] args);
}
