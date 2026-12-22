namespace Fili.PlaySphere.Translations.Interfaces;

public partial interface IMessages
{
    string CollectionDetails_AddGamesToCollection { get; }
    string CollectionDetails_Edit { get; }
    string CollectionDetails_EditCollectionDetails { get; }
    string CollectionDetails_EmptyMessage { get; }
    /// <summary>Takes {0}: the number of games in the collection (more than one, or none).</summary>
    string CollectionDetails_GameCount_Many { get; }
    /// <summary>Takes {0}: the number of games in the collection (one).</summary>
    string CollectionDetails_GameCount_One { get; }
    string CollectionDetails_Remove { get; }
    /// <summary>Takes {0}: the game title; {1}: the collection name.</summary>
    string CollectionDetails_RemoveConfirmMessage { get; }
    string CollectionDetails_RemoveConfirmTitle { get; }
    string CollectionDetails_RemoveFromCollection { get; }
    string CollectionDetails_SortCollection { get; }
    string CollectionDetails_SortCustomOrder { get; }
    string CollectionDetails_SortReleaseYear { get; }
    string CollectionDetails_SortTitleAZ { get; }
    string CollectionDetails_ThisCollectionIsEmpty { get; }
}
