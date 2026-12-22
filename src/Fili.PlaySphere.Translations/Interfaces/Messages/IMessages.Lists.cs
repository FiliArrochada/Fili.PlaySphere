namespace Fili.PlaySphere.Translations.Interfaces;

public partial interface IMessages
{
    /// <summary>Takes {0}: the console's game count; {1}: how many of them are installed.</summary>
    string Lists_ConsoleCounts { get; }
    /// <summary>Takes {0}: the number of games.</summary>
    string Lists_GameCount_Many { get; }
    string Lists_GameCount_One { get; }
    /// <summary>Takes {0}: the number of saves.</summary>
    string Lists_SaveCount_Many { get; }
    string Lists_SaveCount_One { get; }
}
