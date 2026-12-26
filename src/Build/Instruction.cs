namespace LinqLite.Build;

// One instruction of a body: its opcode and the place of its operand in the image.
internal readonly struct Instruction(short code, int operand)
{
    public short Code { get; } = code;

    public int Operand { get; } = operand;
}
