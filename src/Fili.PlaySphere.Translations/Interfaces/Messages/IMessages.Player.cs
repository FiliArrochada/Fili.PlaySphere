namespace Fili.PlaySphere.Translations.Interfaces;

public partial interface IMessages
{
    string Player_AButton { get; }
    string Player_BButton { get; }
    string Player_DPadDown { get; }
    string Player_DPadLeft { get; }
    string Player_DPadRight { get; }
    string Player_DPadUp { get; }
    /// <summary>Takes {0}: the frames per second, a whole number.</summary>
    string Player_Fps { get; }
    string Player_KeysHelp { get; }
    string Player_LoadState { get; }
    string Player_LoadStateF8 { get; }
    string Player_OnScreenControls { get; }
    string Player_PauseOrResume { get; }
    string Player_PauseResumeP { get; }
    string Player_ResetConsole { get; }
    string Player_ResetR { get; }
    string Player_SaveState { get; }
    string Player_SaveStateF5 { get; }
    string Player_StateDoesNotFit { get; }
    string Player_StateLoaded { get; }
    string Player_StateNotSaved { get; }
    string Player_StateSaved { get; }
    string Player_ToggleOnScreenControls { get; }
}
