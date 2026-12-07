namespace ReplicaLibrary.Services.Interfaces.IdentificationInterfaces
{
    public interface IAuthService
    {
        Guid SavePreliminaryAuthorization(Guid userId);
        Guid? GetUserId(Guid preliminaryId);
        void RemovePreliminarySession(Guid preliminaryId);
    }
}
