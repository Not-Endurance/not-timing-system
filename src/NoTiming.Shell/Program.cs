using NoTiming;
using NoTiming.Host.LocalDevelopment;

var builder = NoTimingHost.CreateBuilder(args);

// Set by the Development launch profile only.
if (bool.TryParse(builder.Configuration["START_LOCAL_MONGO"], out var startLocalMongo) && startLocalMongo)
{
    var composeFile = Path.GetFullPath("../../docker/compose.yaml", builder.Environment.ContentRootPath);
    var mongo = new LocalMongo(
        builder.Configuration["MONGO_CONNECTION_STRING"]!,
        () => MongoContainer.Start(composeFile)
    );
    await mongo.EnsureRunning();
}

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    Console.WriteLine(@"******* NoTiming: Using HTTPS Redirection *******");
    app.UseHttpsRedirection();
}

var port = Environment.GetEnvironmentVariable("PORT"); // Supplied by Azure App service
if (port == null)
{
    throw new ApplicationException("Cannot bind NoTiming without port. Provide 'PORT' variable");
}
NoTimingHost.Start(app, port);
