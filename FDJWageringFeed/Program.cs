//var builder = WebApplication.CreateBuilder(args);

//// Add services to the container.

//builder.Services.AddControllers();
//// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
//builder.Services.AddOpenApi();

//var app = builder.Build();

//// Configure the HTTP request pipeline.
//if (app.Environment.IsDevelopment())
//{
//    app.MapOpenApi();
//}

//app.UseHttpsRedirection();

//app.UseAuthorization();

//app.MapControllers();

//app.Run();

using FDJWageringFeed.Feed;
using FDJWageringFeed.Infrastructure.Repositories;
using FDJWageringFeed.Infrastructure.WebSockets;
using FDJWageringFeed.Options;
using FDJWageringFeed.Services;
using System.Net;


var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<IBetRepository, BetRepository>();

builder.Services.AddHostedService<WageringFeedConsumer>();

builder.Services.AddHttpClient<CustomerClient>();

builder.Services.AddScoped<CustomerStatsService>();

builder.Services.Configure<WageringFeedOptions>(
    builder.Configuration.GetSection("WageringFeed"));

builder.Services.AddControllers();

builder.Services.AddSingleton<IWebSocketClient, WebSocketClient>();

builder.Services.AddSingleton<IWebSocketClientFactory, WebSocketClientFactory>();

var app = builder.Build();

app.MapControllers();

app.Run();