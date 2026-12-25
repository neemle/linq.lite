using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Neemle.LinqLite.Tools;

internal sealed partial class ImageAnalysis
{
    private readonly IlImage _image;

    private readonly OwnCode _own;

    private readonly Regex _scope;

    private readonly TokenResolver _resolver;

    private readonly SiteFinder _finder;

    private readonly GuardReader _guards;

    private readonly Dictionary<int, MethodModel> _models = [];

    private readonly HashSet<int> _never = [];

    public ImageAnalysis(IlImage image, string space)
    {
        _image = image;
        _own = new OwnCode(image, space);
        _scope = new Regex(Regex.Escape(space) + @"(\.\w+)?\.");
        _resolver = new TokenResolver(image);
        _finder = new SiteFinder(image, _resolver, new TypeKinds(image), _own);
        _guards = new GuardReader(_resolver, _own);
        FindNeverReturning();
    }

    public MethodModel Model(int method)
    {
        if (!_models.TryGetValue(method, out var model))
        {
            var body = _image.Methods[method];
            var scan = _finder.Find(body);
            scan.Edges.Sort(InOrder);
            model = new MethodModel(Name(method), scan, new FlowGraph(body, Ends), _guards);
            _models.Add(method, model);
        }

        return model;
    }

    public string Name(int method)
    {
        var body = _image.Methods[method];
        return Readable(_image.Types[body.Type].Name) + "." + body.Name;
    }

    public string Readable(string name) => FileMark().Replace(_scope.Replace(name, string.Empty), string.Empty);

    public IEnumerable<int> Called(int method) =>
        _image.Methods[method].Code.SelectMany(_finder.Called);

    // The methods of the image outside the generated code that a method calls, creates with or makes a delegate of.
    public IEnumerable<int> Referenced(int method) =>
        _image.Methods[method].Code.Select(_finder.Referenced).Where(found => found >= 0);

    [GeneratedRegex("<[^<>]*>F[0-9A-F]+__")]
    private static partial Regex FileMark();

    private int InOrder(CallEdge left, CallEdge right)
    {
        var byName = string.CompareOrdinal(Name(left.Method), Name(right.Method));
        var byPlace = byName != 0 ? byName : left.Instruction.CompareTo(right.Instruction);
        return byPlace != 0 ? byPlace : left.Method.CompareTo(right.Method);
    }

    private bool Ends(IlInstruction instruction)
    {
        var targets = _finder.Called(instruction);
        return targets.Count > 0 && targets.All(_never.Contains);
    }

    private void FindNeverReturning()
    {
        var owned = _image.Methods.Values.Where(m => _own.Has(m.Type) && !m.Code.IsEmpty).ToList();
        var found = true;
        while (found)
        {
            found = false;
            foreach (var method in owned.Where(m => !_never.Contains(m.Id)))
            {
                var graph = new FlowGraph(method, Ends);
                if (!graph.Returns(graph.BlockOf(0)))
                {
                    found = _never.Add(method.Id);
                }
            }
        }
    }
}
