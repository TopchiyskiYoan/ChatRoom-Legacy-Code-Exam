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
    public class ChatServiceTests : UnitTestsBase
    {
        private IChatService chatService;

        [SetUp]
        public void SetUp()
        {
            this.chatService = new ChatService(this.dbContext);
        }

        [Test]
        public async Task Test_GetChatDetails_ReturnsCorrectInfo()
        {
            Data.ChatRoom room = this.testDb.LondonChatRoom;
            this.dbContext.Messages.AddRange(
                new Message { Content = "First", ChatRoomId = room.Id, OwnerId = this.testDb.GuestUser.Id },
                new Message { Content = "Second", ChatRoomId = room.Id, OwnerId = this.testDb.GuestUserTwo.Id });
            await this.dbContext.SaveChangesAsync();

            ChatRoomViewModel details = await this.chatService
                .GetChatDetailsAsync(room.Id, this.testDb.GuestUser.Id);

            Assert.That(details, Is.Not.Null);
            Assert.That(details.Id, Is.EqualTo(room.Id));
            Assert.That(details.Name, Is.EqualTo(room.Name));
            Assert.That(details.OwnerId, Is.EqualTo(this.testDb.GuestUser.Id));
            Assert.That(details.CurrentUser, Is.EqualTo(this.testDb.GuestUser.UserName));

            Assert.That(details.Members, Is.EquivalentTo(new[]
            {
                this.testDb.GuestUser.UserName,
                this.testDb.GuestUserTwo.UserName,
            }));

            var messages = details.Messages.ToList();
            Assert.That(messages, Has.Count.EqualTo(2));
            Assert.That(messages[0].Content, Is.EqualTo("First"));
            Assert.That(messages[0].Owner, Is.EqualTo(this.testDb.GuestUser.UserName));
            Assert.That(messages[1].Content, Is.EqualTo("Second"));
            Assert.That(messages[1].Owner, Is.EqualTo(this.testDb.GuestUserTwo.UserName));
        }

        [Test]
        public async Task Test_GetChatDetails_ReturnsNullForMissingRoom()
        {
            ChatRoomViewModel details = await this.chatService
                .GetChatDetailsAsync(-1, this.testDb.GuestUser.Id);

            Assert.That(details, Is.Null);
        }

        [Test]
        public async Task Test_GetChatRoom_ReturnsCorrectInfo()
        {
            ChatRoomModel room = await this.chatService.GetChatRoomAsync(this.testDb.UniChatRoom.Id);

            Assert.That(room, Is.Not.Null);
            Assert.That(room.Id, Is.EqualTo(this.testDb.UniChatRoom.Id));
            Assert.That(room.Name, Is.EqualTo(this.testDb.UniChatRoom.Name));
            Assert.That(room.OwnerId, Is.EqualTo(this.testDb.GuestUserTwo.Id));
            Assert.That(room.Owner, Is.EqualTo(this.testDb.GuestUserTwo.UserName));

            Assert.That(await this.chatService.GetChatRoomAsync(-1), Is.Null);
        }

        [Test]
        public async Task Test_IsMember_ReturnsCorrectResult()
        {
            int roomId = this.testDb.LondonChatRoom.Id;

            Assert.That(await this.chatService.IsMemberAsync(roomId, this.testDb.GuestUser.Id), Is.True);
            Assert.That(await this.chatService.IsMemberAsync(roomId, this.testDb.UserMaria.Id), Is.False);
        }

        [Test]
        public async Task Test_SaveChatRoom_AddsCorrectly()
        {
            int roomsBefore = await this.dbContext.ChatRooms.CountAsync();
            string ownerId = this.testDb.UserMaria.Id;

            int newRoomId = await this.chatService.SaveChatRoomAsync("Maria's Room", ownerId);

            using ApplicationDbContext verifyContext = this.testDb.CreateDbContext();

            Assert.That(await verifyContext.ChatRooms.CountAsync(), Is.EqualTo(roomsBefore + 1));

            Data.ChatRoom savedRoom = await verifyContext.ChatRooms.FindAsync(newRoomId);
            Assert.That(savedRoom, Is.Not.Null);
            Assert.That(savedRoom.Name, Is.EqualTo("Maria's Room"));
            Assert.That(savedRoom.OwnerId, Is.EqualTo(ownerId));

            var members = await verifyContext.ChatRoomsUsers
                .Where(cu => cu.ChatRoomId == newRoomId)
                .Select(cu => cu.ChatUserId)
                .ToListAsync();
            Assert.That(members, Is.EqualTo(new[] { ownerId }));
        }

        [Test]
        public async Task Test_DeleteChatRoom_RemovesCorrectly()
        {
            int roomId = this.testDb.LondonChatRoom.Id;
            this.dbContext.Messages.Add(new Message
            {
                Content = "To be deleted",
                ChatRoomId = roomId,
                OwnerId = this.testDb.GuestUser.Id,
            });
            await this.dbContext.SaveChangesAsync();
            int roomsBefore = await this.dbContext.ChatRooms.CountAsync();

            bool deleted = await this.chatService.DeleteChatRoomAsync(roomId);

            Assert.That(deleted, Is.True);

            using ApplicationDbContext verifyContext = this.testDb.CreateDbContext();
            Assert.That(await verifyContext.ChatRooms.CountAsync(), Is.EqualTo(roomsBefore - 1));
            Assert.That(await verifyContext.ChatRooms.FindAsync(roomId), Is.Null);
            Assert.That(await verifyContext.ChatRoomsUsers.AnyAsync(cu => cu.ChatRoomId == roomId), Is.False);
            Assert.That(await verifyContext.Messages.AnyAsync(m => m.ChatRoomId == roomId), Is.False);

            Assert.That(await verifyContext.ChatRooms.FindAsync(this.testDb.UniChatRoom.Id), Is.Not.Null);
        }

        [Test]
        public async Task Test_DeleteChatRoom_ReturnsFalseForMissingRoom()
        {
            int roomsBefore = await this.dbContext.ChatRooms.CountAsync();

            bool deleted = await this.chatService.DeleteChatRoomAsync(-1);

            Assert.That(deleted, Is.False);
            Assert.That(await this.dbContext.ChatRooms.CountAsync(), Is.EqualTo(roomsBefore));
        }

        [Test]
        public async Task Test_EditChatRoom_ChangesCorrectly()
        {
            int roomId = this.testDb.LondonChatRoom.Id;

            bool edited = await this.chatService.EditChatRoomAsync(roomId, "Trip to Paris");

            Assert.That(edited, Is.True);

            using ApplicationDbContext verifyContext = this.testDb.CreateDbContext();
            Data.ChatRoom room = await verifyContext.ChatRooms.FindAsync(roomId);
            Assert.That(room.Name, Is.EqualTo("Trip to Paris"));
            Assert.That(room.OwnerId, Is.EqualTo(this.testDb.GuestUser.Id));
        }

        [Test]
        public async Task Test_EditChatRoom_ReturnsFalseForMissingRoom()
        {
            bool edited = await this.chatService.EditChatRoomAsync(-1, "Does not exist");

            Assert.That(edited, Is.False);
            Assert.That(await this.dbContext.ChatRooms.AnyAsync(c => c.Name == "Does not exist"), Is.False);
        }
    }
}
