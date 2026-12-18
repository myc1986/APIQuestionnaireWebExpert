namespace Expert.Domain;

// Identities must come exclusively from a validated authentication boundary.
// Issuer and subject are opaque, case-sensitive identifiers; never use email as identity.
public sealed record AccessIdentity(string Issuer, string Subject);

public enum AccessRole { Unspecified, Requester, Expert, Reviewer, Administrator }
public enum RequestOperation { Unspecified, Read, RequestHumanReview, SubmitAnswer, VerifyAnswer, RejectAnswer }

public sealed record AccessActor(AccessIdentity Identity, string Scope, AccessRole Role);

// Load this metadata from trusted persistence, never from a client-supplied request body.
public sealed record RequestAccess(Guid Id, string Scope, AccessIdentity Owner,
    AccessIdentity? AssignedExpert, AccessIdentity? AssignedReviewer, AccessIdentity? AnswerAuthor);

/// <summary>Pure, deny-by-default authorization for a private request, not the canonical question.</summary>
public static class ResourceAccessPolicy
{
    public static bool Allows(AccessActor? actor, RequestAccess? resource, RequestOperation operation)
    {
        if (actor is null || resource is null || resource.Id == Guid.Empty ||
            !Valid(actor.Identity) || !Valid(resource.Owner) ||
            string.IsNullOrWhiteSpace(actor.Scope) || string.IsNullOrWhiteSpace(resource.Scope) ||
            !string.Equals(actor.Scope, resource.Scope, StringComparison.Ordinal))
            return false;

        var identity = actor.Identity;
        var ownsRequest = identity == resource.Owner;
        var assignedExpert = actor.Role == AccessRole.Expert && identity == resource.AssignedExpert;
        var assignedReviewer = actor.Role == AccessRole.Reviewer && identity == resource.AssignedReviewer;
        var independentReviewer = assignedReviewer && !ownsRequest && Valid(resource.AnswerAuthor) &&
            identity != resource.AnswerAuthor;
        var owner = actor.Role == AccessRole.Requester && ownsRequest;

        return operation switch
        {
            RequestOperation.Read => owner || assignedExpert || assignedReviewer,
            RequestOperation.RequestHumanReview => owner,
            RequestOperation.SubmitAnswer => assignedExpert && !ownsRequest,
            RequestOperation.VerifyAnswer or RequestOperation.RejectAnswer => independentReviewer,
            _ => false
        };
    }

    private static bool Valid(AccessIdentity? identity) => identity is not null &&
        !string.IsNullOrWhiteSpace(identity.Issuer) && !string.IsNullOrWhiteSpace(identity.Subject);
}
