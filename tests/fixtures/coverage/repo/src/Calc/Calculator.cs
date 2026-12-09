namespace Calc;

/// <summary>Fixture for coverage tests: line numbers matter, see the README.</summary>
public sealed class Calculator
{

    public int Add(int a, int b) => a + b;


    public int Distance(int a, int b)
    {
        if (a > b)
            return a - b;

        return b - a;
    }

    public int Twice(int a) => Add(a, a);

    public int Never() => 0;
    public sealed class Nested
    {
        public int Inner() => 1;
    }
}
