using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Fili.PlaySphere.Stores;

/// <summary>
/// Real OAuth 2.0 sign-in for a store, using the authorization-code flow with
/// the system browser: the app opens the store's own login page, the user signs
/// in there, and pastes the resulting redirect URL (or code) back into the app.
/// This is the same approach the legendary / gogdl CLIs use, and it keeps
/// credentials out of this application entirely.
/// </summary>
public interface IStoreAuthenticator
{
    string StoreId { get; }

    /// <summary>The store's login page to open in the browser.</summary>
    string AuthorizationUrl { get; }

    /// <summary>Instructions shown in the sign-in dialog.</summary>
    string Instructions { get; }

    /// <summary>True when a stored token exists (may still need refreshing).</summary>
    bool HasStoredSession { get; }

    /// <summary>Display name of the signed-in account, when known.</summary>
    string? AccountName { get; }

    /// <summary>Exchange the pasted redirect URL / authorization code for tokens.</summary>
    Task<StoreAuthResult> CompleteSignInAsync(string pastedValue);

    /// <summary>Ensure a usable access token, refreshing when expired.</summary>
    Task<StoreAuthResult> EnsureSessionAsync();

    /// <summary>Fetch the owned library from the store's API (requires a session).</summary>
    Task<IReadOnlyList<BackendGame>> GetOnlineLibraryAsync();

    /// <summary>Discard stored tokens.</summary>
    void SignOut();
}

public sealed record StoreAuthResult(bool Success, string Message, string? AccountName = null);
