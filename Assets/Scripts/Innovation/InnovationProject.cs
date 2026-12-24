using System;

[System.Serializable]
public class InnovationProject
{
    public InnovationProjectType type;
    public string targetName;   // engineName или platformName
    public int targetLevel;     // уровень, к которому идём
    public int monthsRemaining;
    public int totalMonths;

    public bool IsComplete => monthsRemaining <= 0;

    public float Progress => totalMonths > 0
        ? 1f - (float)monthsRemaining / totalMonths
        : 0f;
}

[System.Serializable]
public enum InnovationProjectType
{
    Engine = 0,
    Platform = 1
}

[System.Serializable]
public class InnovationProjectSaveData
{
    public int type;
    public string targetName;
    public int targetLevel;
    public int monthsRemaining;
    public int totalMonths;
}