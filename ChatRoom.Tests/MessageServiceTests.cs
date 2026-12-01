using System.Threading.Tasks;

using ChatRoom.Data;
using ChatRoom.Services;
using ChatRoom.Services.Contracts;

using Microsoft.EntityFrameworkCore;

using NUnit.Framework;

namespace ChatRoom.Tests
{
    [TestFixture]
    public class MessageServiceTests : UnitTestsBase
    {
        private IMessageService messageService;

        [SetUp]
        public void SetUp()
        {
            this.messageService = new MessageService(this.dbContext);
        }

        [Test]
        public async Task Test_SaveComment_AddsCorrectly()
        {
            int roomId = this.testDb.UniChatRoom.Id;
            string ownerId = this.testDb.GuestUser.Id;
            int messagesBefore = await this.dbContext.Messages.CountAsync();

            int messageId = await this.messageService.SaveMessageAsync(roomId, ownerId, "Hello, university!");

            using ApplicationDbContext verifyContext = this.testDb.CreateDbContext();
            Assert.That(await verifyContext.Messages.CountAsync(), Is.EqualTo(messagesBefore + 1));

            Message message = await verifyContext.Messages.FindAsync(messageId);
            Assert.That(message, Is.Not.Null);
            Assert.That(message.Content, Is.EqualTo("Hello, university!"));
            Assert.That(message.ChatRoomId, Is.EqualTo(roomId));
            Assert.That(message.OwnerId, Is.EqualTo(ownerId));
        }
    }
}
