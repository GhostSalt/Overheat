using KModkit;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Rnd = UnityEngine.Random;

public class MIPS : ISA
{
    public MIPS(KMBombInfo bomb, string[] c) : base(
        new[]
        {
            "MIS",
            "MPS",
            "PNX",
            "KMD"
        },
        new ISACommand[]
        {
            new MIPSCmdA(),
            new MIPSCmdB(),
            new MIPSCmdC(),
            new MIPSCmdD(),
            new MIPSCmdE(),
            new MIPSCmdF()
        }, bomb, c)
    {
        NextRZeroNumber = GenRegisterZero();
    }

    public int NextRZeroNumber;

    public int GenRegisterZero()
    {
        var dDigits = D.ToString().Length;
        var leftDigits = Rnd.Range(D == 0 ? 1 : 0, 9 - dDigits);
        var rightDigits = 8 - leftDigits - dDigits;

        var registerStore = 0;
        for (int i = 0; i < leftDigits; i++)
        {
            registerStore *= 10;
            if (registerStore == 0) registerStore += Rnd.Range(1, 9);
            else registerStore += Rnd.Range(0, 9);
        }
        registerStore *= Mathf.FloorToInt(Mathf.Pow(10, dDigits));
        registerStore += D;
        for (int i = 0; i < rightDigits; i++)
        {
            registerStore *= 10;
            registerStore += Rnd.Range(0, 9);
        }
        return registerStore;
    }

    public override List<string> Autosolve()
    {
        var solveCommands = new List<string>();
        var x = NextRZeroNumber;
        solveCommands.Add(Commands[0].GetID(this));

        var appropriateSpacer = Commands[3].IsValid(this) ? Commands[3].GetID(this) : Commands[4].GetID(this);
        if (GetRegister(1) != 0)
            solveCommands.Add(appropriateSpacer);

        var nString = x.ToString();
        var d = D.ToString();

        while (nString.Substring(0, d.Length) != d)
        {
            solveCommands.Add(Commands[1].GetID(this));
            solveCommands.Add(appropriateSpacer);
            nString = nString.Substring(1, nString.Length - 1);
            while (nString[0] == '0' && nString.Length > 1)
                nString = nString.Substring(1, nString.Length - 1);
        }

        while (nString.Substring(nString.Length - d.Length, d.Length) != d || nString.Length != d.Length)
        {
            solveCommands.Add(Commands[2].GetID(this));
            solveCommands.Add(appropriateSpacer);
            nString = nString.Substring(0, nString.Length - 1);
        }

        solveCommands.RemoveAt(solveCommands.Count - 1);
        solveCommands.Add(Commands[5].GetID(this));
        return solveCommands;
    }
}



public class MIPSCmdA : ISACommand
{
    public override string GetID(ISA isa)
    {
        var ix = (isa.N / 1000) + ((isa.N / 100) % 10);
        return "VZ" + OverheatScript.LargeKeypadLetters[ix % OverheatScript.LargeKeypadLetters.Length];
    }

    public override bool IsValid(ISA isa)
    {
        return true;
    }

    public override CommandReturn HandleCommand(ISA isa)
    {
        var mips = (MIPS)isa;
        var registerStore = mips.NextRZeroNumber;
        mips.NextRZeroNumber = mips.GenRegisterZero();
        isa.SetRegister(0, registerStore);
        return new CommandReturn(registerStore.ToString(), string.Format("{0}: $s0 is now {1}.", GetID(isa), registerStore));
    }
}

public class MIPSCmdB : ISACommand
{
    public override string GetID(ISA isa)
    {
        return "QP" + (isa.B % 2 == 1 ? "Y" : "Z");
    }

    public override bool IsValid(ISA isa)
    {
        return isa.GetRegister(0) >= 10 && isa.GetRegister(1) == 0;
    }

    public override CommandReturn HandleCommand(ISA isa)
    {
        var affectedReg = isa.GetRegister(0);
        isa.SetRegister(1, 1);
        isa.SetRegister(0, affectedReg % Mathf.FloorToInt(Mathf.Pow(10, affectedReg.ToString().Length - 1)));
        return new CommandReturn(isa.GetRegister(0).ToString().PadLeft(8), string.Format("{0}: $s0 is now {1}. $s1 is now 1.", GetID(isa), isa.GetRegister(0)));
    }
}

public class MIPSCmdC : ISACommand
{
    public override string GetID(ISA isa)
    {
        return "YK" + (isa.I % 2 == 1 ? "P" : "V");
    }

    public override bool IsValid(ISA isa)
    {
        return isa.GetRegister(0) >= 10 && isa.GetRegister(1) == 0;
    }

    public override CommandReturn HandleCommand(ISA isa)
    {
        var affectedReg = isa.GetRegister(0);
        isa.SetRegister(1, 1);
        isa.SetRegister(0, affectedReg / 10);
        return new CommandReturn(isa.GetRegister(0).ToString().PadLeft(8), string.Format("{0}: $s0 is now {1}. $s1 is now 1.", GetID(isa), isa.GetRegister(0)));
    }
}

public class MIPSCmdD : ISACommand
{
    public override string GetID(ISA isa)
    {
        return "JVJ";
    }

    public override bool IsValid(ISA isa)
    {
        return isa.P % 2 == isa.S % 2;
    }

    public override CommandReturn HandleCommand(ISA isa)
    {
        isa.SetRegister(1, 0);
        return new CommandReturn("CMD  204", string.Format("{0}: $s1 is now 0.", GetID(isa)));
    }
}

public class MIPSCmdE : ISACommand
{
    public override string GetID(ISA isa)
    {
        return "YPY";
    }

    public override bool IsValid(ISA isa)
    {
        return isa.P % 2 != isa.S % 2;
    }

    public override CommandReturn HandleCommand(ISA isa)
    {
        isa.SetRegister(1, 0);
        return new CommandReturn("CMD  204", string.Format("{0}: $s1 is now 0.", GetID(isa)));
    }
}

public class MIPSCmdF : ISACommand
{
    public override string GetID(ISA isa)
    {
        var ix = ((isa.N / 10) % 10) + (isa.N % 10);
        return "XB" + OverheatScript.LargeKeypadLetters[ix % OverheatScript.LargeKeypadLetters.Length];
    }

    public override bool IsValid(ISA isa)
    {
        return isa.GetRegister(0) == isa.D;
    }

    public override CommandReturn HandleCommand(ISA isa)
    {
        return new CommandReturn("solved", string.Format("{0}: Module solved!", GetID(isa)));
    }
}