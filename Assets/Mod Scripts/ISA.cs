using KModkit;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Rnd = UnityEngine.Random;

public struct CommandReturn
{
    public string Output;
    public string Log;

    public CommandReturn(string output, string log)
    {
        Output = output;
        Log = log;
    }
}

public abstract class ISA
{
    public string ChosenName { get; private set; }

    protected static ISACommand[] Commands { get; private set; }

    public KMBombInfo Bomb { get; private set; }

    public int N { get; private set; }
    public int B { get; private set; }
    public int I { get; private set; }
    public int P { get; private set; }
    public int S { get; private set; }
    public int D { get; private set; }

    public string[] C { get; private set; }

    private Dictionary<int, int> Registers = new Dictionary<int, int>();

    public int GetRegister(int reg) => Registers.ContainsKey(reg) ? Registers[reg] : 0;

    public void SetRegister(int reg, int value)
    {
        if (!Registers.ContainsKey(reg))
            Registers.Add(reg, value);
        else
            Registers[reg] = value;
    }

    public ISA(string[] names, ISACommand[] commands, KMBombInfo bomb, string[] c)
    {
        ChosenName = names.PickRandom();
        Commands = commands;

        Bomb = bomb;

        N = Rnd.Range(0, 10000);
        B = Bomb.GetBatteryCount();
        I = Bomb.GetIndicators().Count();
        P = Bomb.GetPortCount();
        S = Bomb.GetSerialNumberNumbers().Last();
        D = Bomb.GetSerialNumberNumbers().Sum();
        C = c;
    }

    public CommandReturn ExecuteCommand(string cmd)
    {
        foreach (var command in Commands)
            if (command.GetID(this) == cmd)
            {
                if (command.IsValid(this))
                    return command.HandleCommand(this);
                else
                    return new CommandReturn("invalid", string.Format("Command \"{0}\" was attempted, but was not valid. Strike!", cmd));
            }
        return new CommandReturn("not command", string.Format("Command \"{0}\" does not exist in the {1} ISA. Strike!", cmd, ChosenName));
    }

    public abstract List<string> Autosolve();
}
