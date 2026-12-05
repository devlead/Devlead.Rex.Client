namespace Devlead.Rex.Client.Tests.Unit.Api.Data;

public class RexDataConnectionTests
{
    private static readonly RexEndpoint Endpoint = new RexEndpoint.NamedPipe("rex-fake");

    [Test]
    public async Task OpenAsync_Refuses_A_Ticket_That_Is_Not_16_Bytes()
    {
        // Given
        await using var server = new FakeRexServer();

        // When
        Task Open() => RexDataConnection.OpenAsync(
            new FakeRexStreamConnector(server), Endpoint, "not-a-ticket", RexDataConnection.BytesSubprotocol, CancellationToken.None);

        // Then
        await ThrowsTask(Open).IgnoreStackTrace();
    }

    [Test]
    public async Task OpenAsync_Throws_The_Reject_Reason()
    {
        // Given
        await using var server = new FakeRexServer();
        var unknownTicket = System.Buffers.Text.Base64Url.EncodeToString(new byte[16]);

        // When
        Task Open() => RexDataConnection.OpenAsync(
            new FakeRexStreamConnector(server), Endpoint, unknownTicket, RexDataConnection.BytesSubprotocol, CancellationToken.None);

        // Then
        await ThrowsTask(Open).IgnoreStackTrace();
    }

    [Test]
    public async Task Rejected_Describes_Every_Reason()
    {
        // Given
        byte[] reasons = [0x01, 0x02, 0x03, 0x04, 0x05, 0x06, 0x07, 0x7f];

        // When
        var messages = reasons.Select(reason => new RexDataRejectedException(reason).Message);

        // Then
        await Verify(messages);
    }

    [Test]
    public async Task StreamEnd_Describes_How_A_Stream_Ended()
    {
        // Given
        RexStreamEnd[] ends =
        [
            new RexStreamEnd.Ok(),
            new RexStreamEnd.Failed(RexStreamEnd.PolicyStatus, "data stream broke a rule"),
            new RexStreamEnd.Failed(4008, "resource exhausted"),
            new RexStreamEnd.Lost("connection reset"),
        ];

        // When
        var descriptions = ends.Select(end => end.Description);

        // Then
        await Verify(descriptions);
    }
}
