using Xunit;

namespace LinqLite.Integration.Tests;

// ToArray and ToList through the buffer, behind a link that reads the element of the links before it as a wider one.
public sealed class WiderReadBufferTests
{
    private const string Program = """
        using System;
        using System.Collections.Generic;
        using System.Linq;

        Dog[] dogs = { new Dog { V = 1 }, new Dog { V = 2 }, new Dog { V = 3 } };
        string[] names = { "a", "bb", "ccc" };
        var list = new List<Dog>(dogs);
        Show(dogs.Where(x => x.V > 1).Where<Animal>(x => x.V > 2).Where<object>(x => x != null).ToArray());
        Show(names.Select(x => new Dog { V = x.Length }).Where<Animal>(x => x.V > 1).ToArray());
        Show(names.Select(x => new Dog { V = x.Length }).Where<Animal>(x => x.V > 1).ToList());
        Show(list.Where(x => x.V > 1).Where<Animal>(x => x.V > 2).ToArray());
        Show(list.Select(x => x).Where<object>(x => x != null).ToList());
        Show(dogs.Where<Animal>(x => x.V > 1).Select(x => (Dog)x).Where<object>(x => x != null).ToArray());

        static void Show<T>(IEnumerable<T> made)
        {
            var text = made.GetType().ToString();
            foreach (var item in made)
            {
                text += " " + ((Animal)(object)item!).V;
            }

            Console.WriteLine(text);
        }

        class Animal
        {
            public int V { get; init; }
        }

        sealed class Dog : Animal;
        """;

    [Fact]
    public void TheBufferTakesAReferenceToALocalOfTheWiderElement() =>
        Assert.Empty(Harness.Build(Program, generatorsOn: true));

    [Fact]
    public void TheChainsAnswerAsSystemLinqInTheWiderType() =>
        ContinuedTerminalRun.Intercepted(
            Program,
            "Where.Where.Where.ToArray",
            "Select.Where.ToArray",
            "Select.Where.ToList",
            "Where.Where.ToArray",
            "Select.Where.ToList",
            "Where.Select.Where.ToArray");
}
