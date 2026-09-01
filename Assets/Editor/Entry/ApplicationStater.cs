using UnityEditor;

namespace MagicTavern.FrontEngine.Metronome
{
    [InitializeOnLoad]
    public class ApplicationStater
    {
        ApplicationStater()
        {
            ServiceManager.Initialize();
        }
    }
}