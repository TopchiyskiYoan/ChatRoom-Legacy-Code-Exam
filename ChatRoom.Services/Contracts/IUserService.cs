using System.Threading.Tasks;

using ChatRoom.Services.Models.ChatRoom;

namespace ChatRoom.Services.Contracts
{
    public interface IUserService
    {
        Task<UserFormModel> GetUsersToAddAsync(int chatRoomId);

        Task<UserFormModel> GetUsersToRemoveAsync(int chatRoomId);

        Task<MembershipResult> AddUserToRoomAsync(int chatRoomId, string userId, string currentUserId);

        Task<MembershipResult> RemoveUserFromRoomAsync(int chatRoomId, string userId, string currentUserId);
    }
}
