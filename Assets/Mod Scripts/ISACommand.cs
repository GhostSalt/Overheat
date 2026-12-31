using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public abstract class ISACommand
{
    public abstract string GetID(ISA isa);
    public abstract bool IsValid(ISA isa);
    public abstract CommandReturn HandleCommand(ISA isa);
}