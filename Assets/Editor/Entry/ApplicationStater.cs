using UnityEditor;

namespace MagicTavern.FrontEngine.Metronome
{
    [InitializeOnLoad]
    public class ApplicationStater
    {
        ApplicationStater()
        {
            // 仅初始化编辑器服务。运行时入口是 MetroConductor。
            ServiceManager.Initialize();
        }
    }
}