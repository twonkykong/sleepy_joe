using Mirror;

public class LevelsManager : NetworkBehaviour
{
    private int _currentLevel;

    public void LevelCompleted()
    {
        _currentLevel += 1;
        ProcessLevel();
    }

    private void ProcessLevel()
    {
        if (_currentLevel == 1)
        {
            SleepManager.Instance.TargetBedType = BedType.Sofa;
        }
    }
}
