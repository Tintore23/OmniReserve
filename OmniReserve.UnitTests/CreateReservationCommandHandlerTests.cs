using NSubstitute;
using OmniReserve.Application.Common.Interfaces;
using OmniReserve.Application.Reservations.Commands.CreateReservation;
using OmniReserve.Domain.Entities;
using Xunit;

namespace OmniReserve.UnitTests;

public class CreateReservationCommandHandlerTests
{
    [Fact]
    public async Task Handle_WhenValidCommand_ReturnsNewReservationId()
    {
        // Arrange
        var reservationRepoMock = Substitute.For<IReservationRepository>();
        var dbContextMock = Substitute.For<IApplicationDbContext>();

        var roomId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var checkIn = DateTime.UtcNow.AddDays(1);
        var checkOut = DateTime.UtcNow.AddDays(3);
        var totalPrice = 200m;

        reservationRepoMock
            .IsRoomAvailableAsync(Arg.Any<Guid>(), Arg.Any<DateTime>(), Arg.Any<DateTime>())
            .Returns(true);

        var handler = new CreateReservationCommandHandler(reservationRepoMock, dbContextMock);
        var command = new CreateReservationCommand(userId, roomId, checkIn, checkOut, totalPrice);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        Assert.NotEqual(Guid.Empty, result);
        await reservationRepoMock.Received(1).AddAsync(Arg.Any<Reservation>());
    }

    [Fact]
public async Task Handle_WhenRoomIsNotAvailable_ThrowsException()
{
    // Arrange
    var reservationRepoMock = Substitute.For<IReservationRepository>();
    var dbContextMock = Substitute.For<IApplicationDbContext>();

    var roomId = Guid.NewGuid();
    var userId = Guid.NewGuid();
    var checkIn = DateTime.UtcNow.AddDays(1);
    var checkOut = DateTime.UtcNow.AddDays(3);
    var totalPrice = 200m;

    var command = new CreateReservationCommand(userId, roomId, checkIn, checkOut, totalPrice);

    reservationRepoMock
        .IsRoomAvailableAsync(Arg.Any<Guid>(), Arg.Any<DateTime>(), Arg.Any<DateTime>())
        .Returns(false);

    var handler = new CreateReservationCommandHandler(reservationRepoMock, dbContextMock);

    // Act
    var act = () => handler.Handle(command, CancellationToken.None);

    // Assert
    var exception = await Assert.ThrowsAsync<Exception>(act);
    Assert.Equal("La habitación seleccionada ya está ocupada en el rango de fechas solicitado.", exception.Message);
    await reservationRepoMock.DidNotReceive().AddAsync(Arg.Any<Reservation>());
}
}