using System.Linq;
using System.Threading.Tasks;

using ChatRoom.Data;
using ChatRoom.Services;
using ChatRoom.Services.Contracts;
using ChatRoom.Services.Models.ChatRoom;

using Microsoft.EntityFrameworkCore;

using NUnit.Framework;

namespace ChatRoom.Tests
{
    [TestFixture]
    public class UserServiceTests : UnitTestsBase
    {
        private IUserService userService;

        [SetUp]
        public void SetUp()
        {
            this.userService = new UserService(this.dbContext);
        }

        [Test]
        public async Task Test_GetUsersToAdd_ReturnsCorrectUsers()
        {
            UserFormModel model = await this.userService.GetUsersToAddAsync(this.testDb.LondonChatRoom.Id);

            Assert.That(model, Is.Not.Null);
            Assert.That(model.Id, Is.EqualTo(this.testDb.LondonChatRoom.Id));
            Assert.That(model.RoomName, Is.EqualTo(this.testDb.LondonChatRoom.Name));
            Assert.That(model.Users.Select(u => u.Id), Is.EqualTo(new[] { this.testDb.UserMaria.Id }));
            Assert.That(model.Users.Single().UserName, Is.EqualTo(this.testDb.UserMaria.UserName));
        }

        [Test]
        public async Task Test_GetUsersToAdd_ReturnsNullForMissingRoom()
        {
            Assert.That(await this.userService.GetUsersToAddAsync(-1), Is.Null);
        }

        [Test]
        public async Task Test_AddUserToRoom_AddsCorrectly()
        {
            int roomId = this.testDb.LondonChatRoom.Id;
            string ownerId = this.testDb.GuestUser.Id;
            string mariaId = this.testDb.UserMaria.Id;

            MembershipResult result = await this.userService.AddUserToRoomAsync(roomId, mariaId, ownerId);

            Assert.That(result, Is.EqualTo(MembershipResult.Success));

            using ApplicationDbContext verifyContext = this.testDb.CreateDbContext();
            var members = await verifyContext.ChatRoomsUsers
                .Where(cu => cu.ChatRoomId == roomId)
                .Select(cu => cu.ChatUserId)
                .ToListAsync();
            Assert.That(members, Is.EquivalentTo(new[] { ownerId, this.testDb.GuestUserTwo.Id, mariaId }));

            UserFormModel candidates = await new UserService(verifyContext).GetUsersToAddAsync(roomId);
            Assert.That(candidates.Users, Is.Empty);
        }

        [Test]
        public async Task Test_AddUserToRoom_DoesNotAddDuplicate()
        {
            int roomId = this.testDb.LondonChatRoom.Id;
            int membersBefore = await this.CountMembersAsync(roomId);

            MembershipResult result = await this.userService
                .AddUserToRoomAsync(roomId, this.testDb.GuestUserTwo.Id, this.testDb.GuestUser.Id);

            Assert.That(result, Is.EqualTo(MembershipResult.AlreadyMember));
            Assert.That(await this.CountMembersAsync(roomId), Is.EqualTo(membersBefore));
        }

        [Test]
        public async Task Test_AddUserToRoom_FailsForMissingRoom()
        {
            int totalBefore = await this.dbContext.ChatRoomsUsers.CountAsync();

            MembershipResult result = await this.userService
                .AddUserToRoomAsync(-1, this.testDb.UserMaria.Id, this.testDb.GuestUser.Id);

            Assert.That(result, Is.EqualTo(MembershipResult.RoomNotFound));
            Assert.That(await this.dbContext.ChatRoomsUsers.CountAsync(), Is.EqualTo(totalBefore));
        }

        [Test]
        public async Task Test_AddUserToRoom_FailsForMissingUser()
        {
            int roomId = this.testDb.LondonChatRoom.Id;
            int membersBefore = await this.CountMembersAsync(roomId);

            MembershipResult result = await this.userService
                .AddUserToRoomAsync(roomId, "missing-user-id", this.testDb.GuestUser.Id);

            Assert.That(result, Is.EqualTo(MembershipResult.UserNotFound));
            Assert.That(await this.CountMembersAsync(roomId), Is.EqualTo(membersBefore));
        }

        [Test]
        public async Task Test_AddUserToRoom_FailsForNonOwner()
        {
            int roomId = this.testDb.LondonChatRoom.Id;
            int membersBefore = await this.CountMembersAsync(roomId);

            MembershipResult result = await this.userService
                .AddUserToRoomAsync(roomId, this.testDb.UserMaria.Id, this.testDb.GuestUserTwo.Id);

            Assert.That(result, Is.EqualTo(MembershipResult.NotOwner));
            Assert.That(await this.CountMembersAsync(roomId), Is.EqualTo(membersBefore));
            Assert.That(await this.dbContext.ChatRoomsUsers
                .AnyAsync(cu => cu.ChatRoomId == roomId && cu.ChatUserId == this.testDb.UserMaria.Id), Is.False);
        }

        [Test]
        public async Task Test_GetUsersToRemove_ReturnsCorrectUsers()
        {
            UserFormModel model = await this.userService.GetUsersToRemoveAsync(this.testDb.LondonChatRoom.Id);

            Assert.That(model, Is.Not.Null);
            Assert.That(model.Id, Is.EqualTo(this.testDb.LondonChatRoom.Id));
            Assert.That(model.RoomName, Is.EqualTo(this.testDb.LondonChatRoom.Name));
            Assert.That(model.Users.Select(u => u.Id), Is.EqualTo(new[] { this.testDb.GuestUserTwo.Id }));
            Assert.That(model.Users.Single().UserName, Is.EqualTo(this.testDb.GuestUserTwo.UserName));
        }

        [Test]
        public async Task Test_GetUsersToRemove_ReturnsNullForMissingRoom()
        {
            Assert.That(await this.userService.GetUsersToRemoveAsync(-1), Is.Null);
        }

        [Test]
        public async Task Test_RemoveUserFromRoom_RemovesCorrectly()
        {
            int roomId = this.testDb.LondonChatRoom.Id;
            string ownerId = this.testDb.GuestUser.Id;
            string guestTwoId = this.testDb.GuestUserTwo.Id;

            MembershipResult result = await this.userService.RemoveUserFromRoomAsync(roomId, guestTwoId, ownerId);

            Assert.That(result, Is.EqualTo(MembershipResult.Success));

            using ApplicationDbContext verifyContext = this.testDb.CreateDbContext();
            var members = await verifyContext.ChatRoomsUsers
                .Where(cu => cu.ChatRoomId == roomId)
                .Select(cu => cu.ChatUserId)
                .ToListAsync();
            Assert.That(members, Is.EqualTo(new[] { ownerId }));

            Assert.That(await verifyContext.ChatRoomsUsers
                .AnyAsync(cu => cu.ChatRoomId == this.testDb.UniChatRoom.Id && cu.ChatUserId == guestTwoId), Is.True);
        }

        [Test]
        public async Task Test_RemoveUserFromRoom_FailsForNonMember()
        {
            int roomId = this.testDb.LondonChatRoom.Id;
            int membersBefore = await this.CountMembersAsync(roomId);

            MembershipResult result = await this.userService
                .RemoveUserFromRoomAsync(roomId, this.testDb.UserMaria.Id, this.testDb.GuestUser.Id);

            Assert.That(result, Is.EqualTo(MembershipResult.NotMember));
            Assert.That(await this.CountMembersAsync(roomId), Is.EqualTo(membersBefore));
        }

        [Test]
        public async Task Test_RemoveUserFromRoom_FailsForOwner()
        {
            int roomId = this.testDb.LondonChatRoom.Id;
            string ownerId = this.testDb.GuestUser.Id;
            int membersBefore = await this.CountMembersAsync(roomId);

            MembershipResult result = await this.userService.RemoveUserFromRoomAsync(roomId, ownerId, ownerId);

            Assert.That(result, Is.EqualTo(MembershipResult.CannotRemoveOwner));
            Assert.That(await this.CountMembersAsync(roomId), Is.EqualTo(membersBefore));
        }

        [Test]
        public async Task Test_RemoveUserFromRoom_FailsForMissingRoomOrUser()
        {
            int totalBefore = await this.dbContext.ChatRoomsUsers.CountAsync();

            MembershipResult missingRoom = await this.userService
                .RemoveUserFromRoomAsync(-1, this.testDb.GuestUserTwo.Id, this.testDb.GuestUser.Id);
            MembershipResult missingUser = await this.userService
                .RemoveUserFromRoomAsync(this.testDb.LondonChatRoom.Id, "missing-user-id", this.testDb.GuestUser.Id);

            Assert.That(missingRoom, Is.EqualTo(MembershipResult.RoomNotFound));
            Assert.That(missingUser, Is.EqualTo(MembershipResult.UserNotFound));
            Assert.That(await this.dbContext.ChatRoomsUsers.CountAsync(), Is.EqualTo(totalBefore));
        }

        [Test]
        public async Task Test_RemoveUserFromRoom_FailsForNonOwner()
        {
            int roomId = this.testDb.UniChatRoom.Id;
            int membersBefore = await this.CountMembersAsync(roomId);

            MembershipResult result = await this.userService
                .RemoveUserFromRoomAsync(roomId, this.testDb.GuestUserTwo.Id, this.testDb.GuestUser.Id);

            Assert.That(result, Is.EqualTo(MembershipResult.NotOwner));
            Assert.That(await this.CountMembersAsync(roomId), Is.EqualTo(membersBefore));
        }

        private async Task<int> CountMembersAsync(int roomId)
        {
            using ApplicationDbContext context = this.testDb.CreateDbContext();

            return await context.ChatRoomsUsers.CountAsync(cu => cu.ChatRoomId == roomId);
        }
    }
}
