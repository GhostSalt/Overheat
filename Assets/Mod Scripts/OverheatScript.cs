using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using KModkit;
using Rnd = UnityEngine.Random;

enum CoolantType
{
    Fire,
    Water,
    Air,
    Earth,
    Salt,
    Phosphorous,
    Sulfur,
    Arsenic,
    Antimony,

    Gold,
    Silver,
    Mercury,
    Copper,
    Oxygen,
    Iron,
    Tin,
    Lead,
    Bismuth
}

public class OverheatScript : MonoBehaviour
{
    static int _moduleIdCounter = 1;
    int _moduleID = 0;

    public KMBombModule Module;
    public KMBombInfo Bomb;
    public KMAudio Audio;

    public KMSelectable[] PrimaryKeypad;
    public KMSelectable[] SecondaryKeypad;

    private float PrimaryKeyInitPos;
    private float SecondaryKeyInitPos;

    public float PrimaryKeyEndPos;
    public float SecondaryKeyEndPos;

    public TextMesh TopDisplay;
    public MeshRenderer TopDisplayMesh;
    public TextMesh TemperatureDisplay;
    public MeshRenderer TemperatureDisplayMesh;
    public GameObject CrackA;
    public GameObject CrackB;

    public MeshRenderer HeatedBG;
    public MeshRenderer HeatedHole;
    public MeshRenderer HeatedCage;
    public MeshRenderer[] AllHeatedBases;
    public MeshRenderer[] AllLEDs;
    public SpriteRenderer[] AllDots;

    public Color HeatedBaseInitColour;
    public Color HeatedBaseHotColour;

    public CoolantTube[] AllTubes;
    public Color[] LiquidColours;
    public SpriteRenderer[] AllCoolantRends;
    public Sprite[] AllCoolantSymbols;

    public Transform CoolSoundTransform;

    private float CurrentTemperature;

    private float CoolantReductionTimer;
    private float CoolantReductionRate;
    private const float CoolantReductionRateSmall = 0.5f;
    private const float CoolantReductionRateLarge = 0.2f;
    private const float CoolantReductionRateStrike = 0.1f;
    private float CoolantReduction;
    private const float CoolantReductionSmall = 5f;
    private const float CoolantReductionLarge = 50f;
    private const float CoolantReductionStrike = 100f;

    private const float TemperatureAcceleration = 0.1f;

    private float TemperatureVelocity;
    private const float StartingTemperatureVelocity = 0.2f;
    private const float MaxTemperatureVelocity = 3f;
    private const float MaxTemperatureVelocityHot = 2f;
    private const float TemperatureVelocitySolved = -0.6f;

    private const float MinTemperature = 20f;
    private const float OperableTemperature = 80f;
    private const float AtbashTemperature = 130f;
    private const float GarbleTemperature = 180f;
    private const float AlarmTemperature = 200f;
    private const float MaxTemperature = 233f;

    private Coroutine[] PrimaryKeyAnimCoroutines;
    private Coroutine[] SecondaryKeyAnimCoroutines;

    private bool[] SecondaryKeyStates;

    private CoolantType[] AllCoolants = new CoolantType[4];
    private CoolantType[] RequiredCoolants = new[]
    {
        CoolantType.Fire,
        CoolantType.Air,
        CoolantType.Earth,
        CoolantType.Phosphorous,
        CoolantType.Sulfur,
        CoolantType.Arsenic,
        CoolantType.Antimony
    };

    private bool IsFailed;
    private bool IsCracked, IsBroken;
    private bool IsAlarmPlaying;
    private bool IsTempStruck;
    private bool IsCommandEverExecuted;

    private ISA ChosenISA;
    private string CurrentCommandInput = "";
    private string PreviousCommandOutput = "";
    private bool IsProcessingCommands;
    private bool IsModuleSolved, WillModuleSolve;

    private float DisplayColour;
    private const float DisplayMaxFog = 0.15f;

    private KMAudio.KMAudioRef Sound;

    public const string LargeKeypadLetters = "BJKPQVXYZ";
    public static readonly string[] CoolantNames = new[] {
        "FXK", "WSP", "ALJ", "ETV", "SLZ", "PHX", "SCY", "ASB", "SBQ",
        "AUB", "AGX", "HGQ", "CUP", "OXY", "FEK", "SNV", "PBJ", "BIZ"
    };

    private void Awake()
    {
        _moduleID = _moduleIdCounter++;

        do AllCoolants = Enum.GetValues(typeof(CoolantType)).Cast<CoolantType>().ToList().Shuffle().ToArray(); while (!AllCoolants.Any(x => RequiredCoolants.Contains(x)));
        for (int i = 0; i < AllCoolantRends.Length; i++)
        {
            AllCoolantRends[i].sprite = AllCoolantSymbols[(int)AllCoolants[i]];
            AllTubes[i].SetColour(LiquidColours[(int)AllCoolants[i]]);
        }

        PrimaryKeyInitPos = PrimaryKeypad[0].transform.localPosition.y;
        SecondaryKeyInitPos = SecondaryKeypad[0].transform.localPosition.y;

        PrimaryKeyAnimCoroutines = new Coroutine[PrimaryKeypad.Length];
        SecondaryKeyAnimCoroutines = new Coroutine[SecondaryKeypad.Length];
        SecondaryKeyStates = new bool[SecondaryKeypad.Length];

        TemperatureVelocity = 0;
        CurrentTemperature = MinTemperature;
        UpdateTemperatureRends();
        StartCoroutine(HandleHeating());

        SetDisplayVisibility(0);
        TopDisplay.text = "";

        Bomb.OnBombExploded += delegate { if (Sound != null) Sound.StopSound(); };
        Bomb.OnBombSolved += delegate { if (Sound != null) Sound.StopSound(); };

        for (int i = 0; i < PrimaryKeypad.Length; i++)
        {
            int x = i;
            PrimaryKeypad[x].OnInteract += delegate { PrimaryKeyPressed(x); return false; };
        }
        for (int i = 0; i < SecondaryKeypad.Length; i++)
        {
            int x = i;
            SecondaryKeypad[x].OnInteract += delegate { SecondaryKeyPressed(x); return false; };
        }

        CrackA.SetActive(false);
        CrackB.SetActive(false);
    }

    private void Start()
    {
        var chosen = Rnd.Range(0, 2);
        var c = AllCoolants.Select(x => CoolantNames[(int)x]).ToArray();
        switch (chosen)
        {
            case 0:
                ChosenISA = new MIPS(Bomb, c);
                break;
            case 1:
            default:
                ChosenISA = new RISC(Bomb, c);
                break;
        }

        Debug.LogFormat("[Overheat #{0}] This module's ISA is {1}. N is {2}.", _moduleID, ChosenISA.ChosenName, ChosenISA.N);
        Debug.LogFormat("[Overheat #{0}] This sequence of commands will solve the module: {1}.", _moduleID, ChosenISA.Autosolve().Join(", "));
    }

    private IEnumerator HandleStrike()
    {
        Module.HandleStrike();
        yield return "strike";
    }

    private void ClearSmallKeypad()
    {
        SecondaryKeyStates = new bool[4];
        foreach (var led in AllLEDs) led.material.color = Color.black;
    }

    private void PrimaryKeyPressed(int pos)
    {
        PrimaryKeypad[pos].AddInteractionPunch();
        Audio.PlaySoundAtTransform("key press", PrimaryKeypad[pos].transform);
        if (PrimaryKeyAnimCoroutines[pos] != null)
            StopCoroutine(PrimaryKeyAnimCoroutines[pos]);
        PrimaryKeyAnimCoroutines[pos] = StartCoroutine(AnimateButton(PrimaryKeypad[pos].transform, PrimaryKeyInitPos, PrimaryKeyEndPos));

        if (!IsModuleSolved)
        {
            if (pos == 8 && SecondaryKeyStates.Any(x => x))
            {
                if (CoolantReductionTimer <= 0)
                {
                    var validity = AllCoolants.Select(x => IsCoolantValid(x)).ToList();
                    if (AllCoolants.Contains(CoolantType.Bismuth))
                        validity[Array.IndexOf(AllCoolants, CoolantType.Bismuth)] = validity.Count(x => x) == 2;
                    var isHalf = false;
                    for (int i = 0; i < 4; i++)
                        if (SecondaryKeyStates[i]) AllTubes[i].Animate();
                    for (int i = 0; i < 4; i++)
                    {
                        if (!validity[i] && SecondaryKeyStates[i])
                        {
                            StartCoroutine(HandleStrike());
                            Audio.PlaySoundAtTransform("cool strike", CoolSoundTransform);
                            CoolantReduction = CoolantReductionStrike;
                            CoolantReductionRate = CoolantReductionRateStrike;

                            Debug.LogFormat("[Overheat #{0}] You selected the following coolants: {1}. The following coolants were invalid: {2}. Strike!", _moduleID,
                                SecondaryKeyStates.Select((x, ix) => x ? CoolantNames[(int)AllCoolants[ix]] : "").Where(x => x != "").Join(", "),
                                SecondaryKeyStates.Select((x, ix) => x && !validity[ix] ? CoolantNames[(int)AllCoolants[ix]] : "").Where(x => x != "").Join(", "));

                            ClearSmallKeypad();

                            TemperatureVelocity = 0f;
                            CoolantReductionTimer = 1f;

                            return;
                        }
                        else if (validity[i] && !SecondaryKeyStates[i])
                            isHalf = true;
                    }
                    if (isHalf)
                    {
                        Audio.PlaySoundAtTransform("cool small", CoolSoundTransform);
                        CoolantReduction = CoolantReductionSmall;
                        CoolantReductionRate = CoolantReductionRateSmall;
                    }
                    else
                    {
                        Audio.PlaySoundAtTransform("cool large", CoolSoundTransform);
                        Audio.PlaySoundAtTransform("yay", CoolSoundTransform);
                        CoolantReduction = CoolantReductionLarge;
                        CoolantReductionRate = CoolantReductionRateLarge;
                    }

                    ClearSmallKeypad();

                    TemperatureVelocity = 0f;
                    CoolantReductionTimer = 1f; // while this is greater than 0, coolant will reduce the temperature. this is a bodge
                }
            }
            else if (CurrentTemperature < OperableTemperature && !IsProcessingCommands)
            {
                if (IsBroken && Rnd.Range(0, 3) == 0) return;
                Audio.PlaySoundAtTransform("press " + (pos + 1), PrimaryKeypad[pos].transform);
                CurrentCommandInput += LargeKeypadLetters[pos];
                var inputs = CurrentCommandInput.Length;
                SetDisplayVisibility(inputs);

                if (inputs >= 3)
                {
                    CommandReturn output;
                    if (CurrentCommandInput == "PQV")
                        output = new CommandReturn(ChosenISA.ChosenName + " " + ChosenISA.N.ToString("0000"), "");
                    else output = ChosenISA.ExecuteCommand(CurrentCommandInput);
                    CurrentCommandInput = "";
                    IsProcessingCommands = true;

                    var notCommand = output.Output == "not command";
                    var invalid = output.Output == "invalid";
                    var solved = output.Output == "solved";
                    WillModuleSolve = solved;

                    StartCoroutine(ProcessCommand(notCommand, invalid, solved, output));

                    if (output.Log != "")
                        Debug.LogFormat("[Overheat #{0}] {1}", _moduleID, output.Log);
                }
            }
            else
            {
                Audio.PlaySoundAtTransform("no", PrimaryKeypad[4].transform);
            }
        }
    }

    private IEnumerator ProcessCommand(bool notCommand, bool invalid, bool solved, CommandReturn output)
    {
        if (Sound != null)
            Sound.StopSound();
        Sound = Audio.HandlePlaySoundAtTransformWithRef("calculate", transform, false);

        for (int i = 4; i < 6; i++)
        {
            yield return new WaitForSeconds(0.1f);
            SetDisplayVisibility(i);
        }
        for (int i = 1; i < 6; i++)
        {
            yield return new WaitForSeconds(0.1f);
            SetDisplayVisibility(i);
        }
        for (int i = 1; i < Rnd.Range(3, 7); i++)
        {
            yield return new WaitForSeconds(0.1f);
            SetDisplayVisibility(i);
        }
        yield return new WaitForSeconds(0.1f);
        if (notCommand)
            PreviousCommandOutput = "CMD  400";
        else if (invalid)
            PreviousCommandOutput = "CMD  403";
        else if (solved)
        {
            var chosenCode = Rnd.Range(0, 20);
            if (chosenCode == 0)
                PreviousCommandOutput = "CMD  418";
            else if (chosenCode == 1)
                PreviousCommandOutput = "CMD  451";
            else
                PreviousCommandOutput = "CMD  200";
        }
        else
            PreviousCommandOutput = output.Output;
        UpdateTopText();

        if (Sound != null)
            Sound.StopSound();
        Audio.PlaySoundAtTransform("calculate done", transform);

        SetDisplayVisibility(0);
        IsCommandEverExecuted = true;
        IsProcessingCommands = false;

        if (notCommand || invalid)
        {
            Audio.PlaySoundAtTransform("strike", transform);
            StartCoroutine(HandleStrike());
        }
        else if (solved)
        {
            Audio.PlaySoundAtTransform("solve", transform);
            for (int i = 0; i < SecondaryKeyStates.Length; i++)
                SecondaryKeyStates[i] = false;
            Module.HandlePass();
            IsModuleSolved = true;
            yield return "solve";
        }
    }

    private bool IsCoolantValid(CoolantType coolant)
    {
        var tempTemp = Mathf.FloorToInt(CurrentTemperature);
        switch (coolant)
        {
            case CoolantType.Fire:
                return tempTemp >= 80;
            case CoolantType.Water:
                return tempTemp <= 90 || tempTemp >= 200;
            case CoolantType.Air:
                return ((tempTemp % 100) / 10) < 5;
            case CoolantType.Earth:
                return tempTemp % 10 < 5;

            case CoolantType.Salt:
                return ((tempTemp % 100) / 10) % 2 == 1;
            case CoolantType.Phosphorous:
                return tempTemp % 2 == 1;
            case CoolantType.Sulfur:
                var total = 0;
                while (tempTemp > 0) { total += tempTemp % 10; tempTemp /= 10; }
                return total % 2 == 0;
            case CoolantType.Arsenic:
                return tempTemp % 3 > 0;
            case CoolantType.Antimony:
                var odd = false; var even = false;
                while (tempTemp > 0) { if (tempTemp % 2 == 1) odd = true; else even = true; tempTemp /= 10; }
                return odd && even;

            case CoolantType.Gold:
                return tempTemp.ToString().Contains(Bomb.GetIndicators().Count().ToString());
            case CoolantType.Silver:
                return tempTemp.ToString().Contains(Bomb.GetBatteryCount().ToString());
            case CoolantType.Mercury:
                return Bomb.GetSerialNumberNumbers().Any(x => tempTemp.ToString().Contains(x.ToString()));
            case CoolantType.Copper:
                return tempTemp.ToString().Contains(Bomb.GetPortCount().ToString());

            case CoolantType.Oxygen:
                return IsCommandEverExecuted;
            case CoolantType.Iron:
                return tempTemp.ToString().Contains(Bomb.GetSolvedModuleIDs().Count().ToString());
            case CoolantType.Tin:
                return Bomb.GetSolvedModuleIDs().Count() % 2 == 0;
            case CoolantType.Lead:
                return Bomb.GetSolvedModuleIDs().Count() % 3 == 0;
            // Bismuth is treated differently. it's determined in PrimaryKeyPressed
            default:
                return false;
        }
    }

    private void SetDisplayVisibility(int type)
    {
        switch (type)
        {
            case 0:
                AllDots[0].gameObject.SetActive(false); AllDots[1].gameObject.SetActive(false); AllDots[2].gameObject.SetActive(false);
                TopDisplay.gameObject.SetActive(true);
                break;
            case 1:
                AllDots[0].gameObject.SetActive(true); AllDots[1].gameObject.SetActive(false); AllDots[2].gameObject.SetActive(false);
                TopDisplay.gameObject.SetActive(false);
                break;
            case 2:
                AllDots[0].gameObject.SetActive(true); AllDots[1].gameObject.SetActive(true); AllDots[2].gameObject.SetActive(false);
                TopDisplay.gameObject.SetActive(false);
                break;
            case 3:
                AllDots[0].gameObject.SetActive(true); AllDots[1].gameObject.SetActive(true); AllDots[2].gameObject.SetActive(true);
                TopDisplay.gameObject.SetActive(false);
                break;
            case 4:
                AllDots[0].gameObject.SetActive(false); AllDots[1].gameObject.SetActive(true); AllDots[2].gameObject.SetActive(true);
                TopDisplay.gameObject.SetActive(false);
                break;
            case 5:
            default:
                AllDots[0].gameObject.SetActive(false); AllDots[1].gameObject.SetActive(false); AllDots[2].gameObject.SetActive(true);
                TopDisplay.gameObject.SetActive(false);
                break;
        }
    }

    private IEnumerator GarbleTopText()
    {
        var rend = TopDisplay.GetComponent<MeshRenderer>();
        while (true)
        {
            rend.material.SetTextureOffset("_MainTex", new Vector2(Mathf.Sin(Time.time * 2) / 15, Mathf.Sin(Time.time * 2 * 1.23456789f) / 15));
            TopDisplay.color = new Color(Rnd.Range(0.9f, 1f), Rnd.Range(0.9f, 1f), Rnd.Range(0.9f, 1f), Rnd.Range(0.5f, 1f));
            yield return new WaitForSeconds(0.3f);
        }
    }

    private void UpdateTopText()
    {
        if (!IsCracked)
            TopDisplay.text = PreviousCommandOutput;
        else
        {
            TopDisplay.text = "";
            var letters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
            var numbers = "0123456789";
            foreach (var character in PreviousCommandOutput)
            {
                if (letters.Contains(character))
                    TopDisplay.text += letters[letters.Length - 1 - letters.IndexOf(character)];
                else if (numbers.Contains(character))
                    TopDisplay.text += numbers[(numbers.IndexOf(character) + 1) % numbers.Length];
                else
                    TopDisplay.text += character;
            }
        }
    }

    private void SecondaryKeyPressed(int pos)
    {
        CurrentCommandInput = "";
        SetDisplayVisibility(0);

        SecondaryKeypad[pos].AddInteractionPunch(0.5f);
        Audio.PlaySoundAtTransform("key press", SecondaryKeypad[pos].transform);
        if (SecondaryKeyAnimCoroutines[pos] != null)
            StopCoroutine(SecondaryKeyAnimCoroutines[pos]);
        SecondaryKeyAnimCoroutines[pos] = StartCoroutine(AnimateButton(SecondaryKeypad[pos].transform, SecondaryKeyInitPos, SecondaryKeyEndPos));

        if (!IsModuleSolved)
        {
            SecondaryKeyStates[pos] = !SecondaryKeyStates[pos];
            AllLEDs[pos].material.color = !SecondaryKeyStates[pos] ? Color.black : Color.green;
        }
    }

    private IEnumerator AnimateButton(Transform transform, float initPos, float endPos, float duration = 0.075f)
    {
        float timer = 0;
        while (timer < duration)
        {
            transform.localPosition = new Vector3(transform.localPosition.x, Mathf.Lerp(initPos, endPos, timer / duration), transform.localPosition.z);
            yield return null;
            timer += Time.deltaTime;
        }

        timer = 0;
        while (timer < duration)
        {
            transform.localPosition = new Vector3(transform.localPosition.x, Mathf.Lerp(endPos, initPos, timer / duration), transform.localPosition.z);
            yield return null;
            timer += Time.deltaTime;
        }
        transform.localPosition = new Vector3(transform.localPosition.x, initPos, transform.localPosition.z);
    }

    private IEnumerator HandleHeating()
    {
        float timer = 0;
        while (timer < 30f) // you have 15 extra seconds on bomb load to read edgework and the alchemy symbols
        {
            yield return null;
            timer += Time.deltaTime;
            UpdateTemperatureRends();
        }
        while (true)
        {
            yield return null;
            if (CoolantReductionTimer > 0)
            {
                var tempInit = CurrentTemperature;
                var tempEnd = Math.Max(tempInit - CoolantReduction, MinTemperature);
                while (CoolantReductionTimer > 0)
                {
                    CoolantReductionTimer -= Time.deltaTime * CoolantReductionRate;
                    CurrentTemperature = Easing.InOutCubic(CoolantReductionTimer, tempEnd, tempInit, 1);
                    UpdateTemperatureRends();
                    yield return null;
                }
                CurrentTemperature = tempEnd;
                CoolantReductionTimer = 0;
            }
            else
            {
                TemperatureVelocity = IsModuleSolved ? TemperatureVelocitySolved : Mathf.Max(
                    Math.Min(TemperatureVelocity + (TemperatureAcceleration * Time.deltaTime), (CurrentTemperature >= OperableTemperature ? MaxTemperatureVelocityHot : MaxTemperatureVelocity)),
                    StartingTemperatureVelocity);
                CurrentTemperature = Math.Max(Math.Min(CurrentTemperature + (TemperatureVelocity * Time.deltaTime), MaxTemperature), MinTemperature);
            }
            UpdateTemperatureRends();
        }
    }

    private void UpdateTemperatureRends()
    {
        TemperatureDisplay.text = Mathf.FloorToInt(CurrentTemperature).ToString().PadLeft(3) + "°C";
        if (CoolantReductionTimer > 0)
            TemperatureDisplay.color = Mathf.FloorToInt(Time.time * 6) % 2 == 1 ? new Color(0, 0.5f, 1f) : Color.cyan;
        else if (CurrentTemperature < OperableTemperature)
        {
            var t = Mathf.InverseLerp(MinTemperature, OperableTemperature, CurrentTemperature);
            TemperatureDisplay.color = new Color(1, (Mathf.Min(Mathf.Lerp(2, 0, t), 1) * 0.6f) + 0.4f, (Mathf.Max(Mathf.Lerp(1, -1, t), 0) * 0.6f) + 0.4f);
        }
        else
            TemperatureDisplay.color = Mathf.FloorToInt(Time.time * 6) % 2 == 1 ? Color.red : new Color(0.5f, 0, 0);
        var blend = Mathf.InverseLerp(MinTemperature, MaxTemperature, CurrentTemperature);
        HeatedBG.material.SetFloat("_Blend", blend * 0.3f);
        HeatedHole.material.SetFloat("_Blend", blend * 0.7f);
        HeatedCage.material.SetFloat("_Blend", blend * 0.7f);
        foreach (var rend in AllHeatedBases)
            rend.material.color = Color.Lerp(HeatedBaseInitColour, HeatedBaseHotColour, blend);

        DisplayColour = Math.Max(DisplayColour, Mathf.InverseLerp(OperableTemperature, MaxTemperature, CurrentTemperature) * DisplayMaxFog);
        TopDisplayMesh.material.color = new Color(DisplayColour, DisplayColour, DisplayColour);
        TemperatureDisplayMesh.material.color = new Color(DisplayColour, DisplayColour, DisplayColour);

        if (!IsFailed && CurrentTemperature >= OperableTemperature)
        {
            IsFailed = true;
            Audio.PlaySoundAtTransform("fail", TopDisplay.transform);
            TopDisplay.transform.localScale = Vector3.zero;
            foreach (var dot in AllDots) dot.transform.localScale = Vector3.zero;
        }
        else if (IsFailed && CurrentTemperature < OperableTemperature)
        {
            IsFailed = false;
            TopDisplay.transform.localScale = Vector3.one;
            foreach (var dot in AllDots) dot.transform.localScale = Vector3.one;
        }

        if (!IsCracked && CurrentTemperature >= AtbashTemperature)
        {
            IsCracked = true;
            Audio.PlaySoundAtTransform("crack", TopDisplay.transform);
            CrackA.SetActive(true);
            UpdateTopText();
            Debug.LogFormat("[Overheat #{0}] The module's temperature reached {1} degrees. The top display will now display letters in Atbash, and numbers as themselves + 1.", _moduleID, AtbashTemperature);
        }

        if (!IsBroken && CurrentTemperature >= GarbleTemperature)
        {
            IsBroken = true;
            Audio.PlaySoundAtTransform("break", TopDisplay.transform);
            CrackB.SetActive(true);
            StartCoroutine(GarbleTopText());
            Debug.LogFormat("[Overheat #{0}] The module's temperature reached {1} degrees. The top display is now garbled, and large keypad inputs may fail.", _moduleID, GarbleTemperature);
        }

        if (!IsTempStruck && CurrentTemperature >= MaxTemperature)
        {
            IsAlarmPlaying = false;
            if (Sound != null)
                Sound.StopSound();
            IsTempStruck = true;
            StartCoroutine(HandleStrike());
            Debug.LogFormat("[Overheat #{0}] The module's temperature reached {1} degrees. Strike!", _moduleID, MaxTemperature);
        }
        else if (!IsAlarmPlaying && !IsTempStruck && CurrentTemperature >= AlarmTemperature)
        {
            IsAlarmPlaying = true;
            if (Sound != null)
                Sound.StopSound();
            Sound = Audio.HandlePlaySoundAtTransformWithRef("alarm", transform);
        }
        else if (IsAlarmPlaying && CurrentTemperature < AlarmTemperature)
        {
            IsAlarmPlaying = false;
            if (Sound != null)
                Sound.StopSound();
        }
    }

#pragma warning disable 414
    private string TwitchHelpMessage = "Use '!{0} 124 81' to dispense the top-left, top-right and bottom-right coolants when the module's temperature is 81°C. Use '!{0} PQV' to enter the PQV command (commands may be cancelled if the module's temperature reaches " + OperableTemperature + "°C). Commands may be chained with spaces, but the module won't wait for you to read their outputs.";
#pragma warning restore 414

    IEnumerator ProcessTwitchCommand(string command)
    {
        if (command == "h")
        {
            CurrentTemperature = 179; yield break;
        }
        command = command.ToUpperInvariant();
        var validNums = "0123456789";
        var commandArray = command.Split(' ');
        if (commandArray.All(cmd => cmd.Length == 3 && cmd.All(x => LargeKeypadLetters.Contains(x))))
        {
            yield return null;
            if (CurrentCommandInput.Length > 0)
            {
                SecondaryKeypad[0].OnInteract();
                yield return new WaitForSeconds(0.1f);
                SecondaryKeypad[0].OnInteract();
                yield return new WaitForSeconds(0.1f);
            }
            foreach (var cmd in commandArray)
            {
                while (IsProcessingCommands)
                {
                    yield return null;
                    if (CurrentTemperature >= OperableTemperature)
                    {
                        yield return string.Format("sendtochat The {0} command was cancelled because the module got too hot!", cmd);
                        yield break;
                    }
                }
                while (true)
                {
                    if (CurrentTemperature < OperableTemperature)
                    {
                        var end = CurrentCommandInput.Length == 2;
                        PrimaryKeypad[LargeKeypadLetters.IndexOf(cmd[CurrentCommandInput.Length])].OnInteract();
                        if (end && CurrentCommandInput == "")
                            break;
                        yield return new WaitForSeconds(0.1f);
                    }
                    else
                    {
                        yield return string.Format("sendtochat The {0} command was cancelled because the module got too hot!", cmd);
                        yield break;
                    }
                }
            }
            yield break;
        }
        else if (commandArray.Length == 2 && commandArray[0].All(x => "1234".Contains(x)) && commandArray[0].Distinct().Count() == commandArray[0].Length && commandArray[1].All(x => validNums.Contains(x)))
        {
            var temp = int.Parse(commandArray[1]);
            if (temp < Mathf.FloorToInt(MinTemperature) || temp > Mathf.FloorToInt(MaxTemperature))
            {
                yield return "sendtochaterror Requested temperature is beyond the possible range of temperatures!";
                yield break;
            }
            if (CurrentTemperature > temp)
            {
                yield return "sendtochaterror Requested temperature is too low! The module is hotter than that.";
                yield break;
            }

            for (int i = 0; i < SecondaryKeyStates.Length; i++)
            {
                if (SecondaryKeyStates[i] != commandArray[0].Contains((i + 1).ToString()))
                {
                    yield return null;
                    SecondaryKeypad[i].OnInteract();
                }
            }

            while (CurrentTemperature < temp)
                yield return "trycancel Great googly moogly! Your cooling command was cancelled.";
            if (CurrentTemperature >= Mathf.FloorToInt(temp) + 1)
            {
                yield return "sendtochat Command cancelled! I missed the requested temperature. Sorry!";
                yield break;
            }
            PrimaryKeypad[8].OnInteract();
        }
        else
        {
            yield return "sendtochaterror Invalid command.";
            yield break;
        }
    }

    IEnumerator TwitchHandleForcedSolve()
    {
        while (!WillModuleSolve)
        {
            var commands = ChosenISA.Autosolve();
            var cmdIx = 0;
            while (cmdIx < commands.Count)
            {
                coolingLabel:
                while (CurrentTemperature >= OperableTemperature - 5)
                {
                    while (TemperatureVelocity <= 0)
                    {
                        yield return true;
                        if (CurrentTemperature <= OperableTemperature - 5)
                            goto doneCooling;
                    }
                    var validity = SecondaryKeyStates.Select((x, i) => IsCoolantValid(AllCoolants[i]));
                    if (validity.Any(x => x))
                    {
                        for (int i = 0; i < SecondaryKeyStates.Length; i++)
                        {
                            if (SecondaryKeyStates[i] != IsCoolantValid(AllCoolants[i]))
                            {
                                yield return null;
                                SecondaryKeypad[i].OnInteract();
                            }
                        }
                        if (Enumerable.Range(0, SecondaryKeyStates.Length).All(i => SecondaryKeyStates[i] == IsCoolantValid(AllCoolants[i])))
                            PrimaryKeypad[8].OnInteract();
                    }
                    else
                        yield return true;
                }
                doneCooling:
                while (IsProcessingCommands)
                {
                    yield return true;
                    if (CurrentTemperature >= OperableTemperature - 5)
                        goto coolingLabel;
                }
                if (CurrentCommandInput.Length > 0)
                {
                    SecondaryKeypad[0].OnInteract();
                    yield return new WaitForSeconds(0.1f);
                    SecondaryKeypad[0].OnInteract();
                    yield return new WaitForSeconds(0.1f);
                }
                while (true)
                {
                    if (CurrentTemperature < OperableTemperature)
                    {
                        var end = CurrentCommandInput.Length == 2;
                        PrimaryKeypad[LargeKeypadLetters.IndexOf(commands[cmdIx][CurrentCommandInput.Length])].OnInteract();
                        if (end && CurrentCommandInput == "")
                            break;
                        yield return null;
                    }
                    else
                        goto coolingLabel;
                }
                cmdIx++;
            }
        }
    }
}
