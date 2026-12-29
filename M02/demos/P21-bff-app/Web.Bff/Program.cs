using WebBff;

// Run this BFF alone: dotnet run --project Web.Bff   (the three services must be running too)
var services = new ServiceAddresses("http://localhost:5101", "http://localhost:5102", "http://localhost:5103");
WebBffApp.Build(services).Run();
