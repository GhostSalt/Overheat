using KModkit;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Rnd = UnityEngine.Random;

public class RISC : ISA
{
    public RISC(KMBombInfo bomb, string[] c) : base(
        new[]
        {
            "RIS",
            "RSC",
            "NRL",
            "NKH"
        },
        new ISACommand[]
        {
            new RISCCmdA(),
            new RISCCmdB(),
            new RISCCmdC(),
            new RISCCmdD(),
            new RISCCmdE(),
            new RISCCmdF(),
            new RISCCmdG(),
            new RISCCmdH()
        }, bomb, c)
    {
        NextRFourNumberA = GenEightDigits();
        NextRFourNumberB = GenEightDigits();
        //NextRFourNumberC = GenEightDigits();
    }

    public static int GenEightDigits()
    {
        return Rnd.Range(10000000, 100000000);
    }

    public int NextRFourNumberA;
    public int NextRFourNumberB;
    //public int NextRFourNumberC;

    public override List<string> Autosolve()
    {
        var solveCommands = new List<string>();
        var regFour = GetRegister(4);
        var currentNum = (GetRegister(0) * 8) + (GetRegister(1) * 4) + (GetRegister(2) * 2) + GetRegister(3);

        if (GetRegister(5) == 0)
        {
            var target = (S + B + regFour) % 16;
            SetBinary(target, currentNum, solveCommands);
            currentNum = target;
            regFour = NextRFourNumberA;
            solveCommands.Add(Commands[4].GetID(this));
        }
        if (GetRegister(6) == 0)
        {
            var target = (D + I + regFour) % 16;
            SetBinary(target, currentNum, solveCommands);
            currentNum = target;
            regFour = NextRFourNumberB;
            solveCommands.Add(Commands[5].GetID(this));
        }
        if (GetRegister(7) == 0)
        {
            var target = (N + P + regFour) % 16;
            SetBinary(target, currentNum, solveCommands);
            solveCommands.Add(Commands[6].GetID(this));
        }
        
        solveCommands.Add(Commands[7].GetID(this));

        return solveCommands;
    }

    private void SetBinary(int goal, int currentNum, List<string> list)
    {
        if (currentNum / 8 != goal / 8)
            list.Add(Commands[0].GetID(this));
        if ((currentNum / 4) % 2 != (goal / 4) % 2)
            list.Add(Commands[1].GetID(this));
        if ((currentNum / 2) % 2 != (goal / 2) % 2)
            list.Add(Commands[2].GetID(this));
        if (currentNum % 2 != goal % 2)
            list.Add(Commands[3].GetID(this));
    }
}



public class RISCCmdA : ISACommand
{
    public override string GetID(ISA isa)
    {
        return "JQ" + isa.C[(isa.N / 1000) % 2 == 1 ? 0 : 1].Last();
    }

    public override bool IsValid(ISA isa)
    {
        return true;
    }

    public override CommandReturn HandleCommand(ISA isa)
    {
        var registerStore = 1 - isa.GetRegister(0);
        isa.SetRegister(0, registerStore);
        return new CommandReturn(registerStore.ToString("00000000"), string.Format("{0}: $s0 is now {1}.", GetID(isa), registerStore));
    }
}

public class RISCCmdB : ISACommand
{
    public override string GetID(ISA isa)
    {
        return "ZZ" + isa.C[(isa.N / 100) % 2 == 0 ? 0 : 2].Last();
    }

    public override bool IsValid(ISA isa)
    {
        return true;
    }

    public override CommandReturn HandleCommand(ISA isa)
    {
        var registerStore = 1 - isa.GetRegister(1);
        isa.SetRegister(1, registerStore);
        return new CommandReturn(registerStore.ToString("00000000"), string.Format("{0}: $s1 is now {1}.", GetID(isa), registerStore));
    }
}

public class RISCCmdC : ISACommand
{
    public override string GetID(ISA isa)
    {
        return "PK" + isa.C[(isa.N / 10) % 10 < 5 ? 1 : 3].Last();
    }

    public override bool IsValid(ISA isa)
    {
        return true;
    }

    public override CommandReturn HandleCommand(ISA isa)
    {
        var registerStore = 1 - isa.GetRegister(2);
        isa.SetRegister(2, registerStore);
        return new CommandReturn(registerStore.ToString("00000000"), string.Format("{0}: $s2 is now {1}.", GetID(isa), registerStore));
    }
}

public class RISCCmdD : ISACommand
{
    public override string GetID(ISA isa)
    {
        return "YQ" + isa.C[isa.N % 10 >= 5 ? 2 : 3].Last();
    }

    public override bool IsValid(ISA isa)
    {
        return true;
    }

    public override CommandReturn HandleCommand(ISA isa)
    {
        var registerStore = 1 - isa.GetRegister(3);
        isa.SetRegister(3, registerStore);
        return new CommandReturn(registerStore.ToString("00000000"), string.Format("{0}: $s3 is now {1}.", GetID(isa), registerStore));
    }
}

public class RISCCmdE : ISACommand
{
    public override string GetID(ISA isa)
    {
        return "BYY";
    }

    public override bool IsValid(ISA isa)
    {
        return (isa.GetRegister(0) * 8) + (isa.GetRegister(1) * 4) + (isa.GetRegister(2) * 2) + isa.GetRegister(3) == (isa.S + isa.B + isa.GetRegister(4)) % 16;
    }

    public override CommandReturn HandleCommand(ISA isa)
    {
        var risc = (RISC)isa;
        var registerStore = risc.NextRFourNumberA;
        risc.NextRFourNumberA = RISC.GenEightDigits();
        isa.SetRegister(4, registerStore);
        isa.SetRegister(5, 1);
        return new CommandReturn(registerStore.ToString(), string.Format("{0}: $s4 is now {1}. $s5 is now 1.", GetID(isa), registerStore));
    }
}

public class RISCCmdF : ISACommand
{
    public override string GetID(ISA isa)
    {
        return "YZX";
    }

    public override bool IsValid(ISA isa)
    {
        return (isa.GetRegister(0) * 8) + (isa.GetRegister(1) * 4) + (isa.GetRegister(2) * 2) + isa.GetRegister(3) == (isa.D + isa.I + isa.GetRegister(4)) % 16;
    }

    public override CommandReturn HandleCommand(ISA isa)
    {
        var risc = (RISC)isa;
        var registerStore = risc.NextRFourNumberB;
        risc.NextRFourNumberB = RISC.GenEightDigits();
        isa.SetRegister(4, registerStore);
        isa.SetRegister(6, 1);
        return new CommandReturn(registerStore.ToString(), string.Format("{0}: $s4 is now {1}. $s6 is now 1.", GetID(isa), registerStore));
    }
}

public class RISCCmdG : ISACommand
{
    public override string GetID(ISA isa)
    {
        return "QJV";
    }

    public override bool IsValid(ISA isa)
    {
        return (isa.GetRegister(0) * 8) + (isa.GetRegister(1) * 4) + (isa.GetRegister(2) * 2) + isa.GetRegister(3) == (isa.N + isa.P + isa.GetRegister(4)) % 16;
    }

    public override CommandReturn HandleCommand(ISA isa)
    {
        /*var risc = (RISC)isa;
        var registerStore = risc.NextRFourNumberC;
        risc.NextRFourNumberC = RISC.GenEightDigits();
        isa.SetRegister(4, registerStore);
        isa.SetRegister(7, 1);
        return new CommandReturn(registerStore.ToString(), string.Format("{0}: $s4 is now {1}. $s7 is now 1.", GetID(isa), registerStore));*/
        var registerStore = RISC.GenEightDigits();
        isa.SetRegister(4, registerStore);
        isa.SetRegister(7, 1);
        return new CommandReturn(registerStore.ToString(), string.Format("{0}: $s4 is now {1}. $s7 is now 1.", GetID(isa), registerStore));
    }
}

public class RISCCmdH : ISACommand
{
    public override string GetID(ISA isa)
    {
        var ix = (isa.N / 1000) + ((isa.N / 100) % 10) + ((isa.N / 10) % 10) + (isa.N % 10);
        return "ZV" + isa.C[ix % 4].Last();
    }

    public override bool IsValid(ISA isa)
    {
        return isa.GetRegister(5) == 1 && isa.GetRegister(6) == 1 && isa.GetRegister(7) == 1;
    }

    public override CommandReturn HandleCommand(ISA isa)
    {
        return new CommandReturn("solved", string.Format("{0}: Module solved!", GetID(isa)));
    }
}