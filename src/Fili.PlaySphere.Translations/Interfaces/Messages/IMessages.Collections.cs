namespace Fili.PlaySphere.Translations.Interfaces;

public partial interface IMessages
{
    string Collections_CreateACollection { get; }
    string Collections_CreateYourFirstCollection { get; }
    string Collections_CuratedAutomatically { get; }
    string Collections_DeleteCollection { get; }
    /// <summary>Takes {0}: the collection name.</summary>
    string Collections_DeleteConfirmMessage { get; }
    string Collections_DeleteConfirmTitle { get; }
    string Collections_GroupGamesHoweverYouLikeMoods { get; }
    string Collections_Intro { get; }
    string Collections_NewCollection { get; }
    string Collections_NoCollectionsYet { get; }
    string Collections_Rename { get; }
    string Collections_RenameCollection { get; }
    string Collections_YourCollections { get; }
}
