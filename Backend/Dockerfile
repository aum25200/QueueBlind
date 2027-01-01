FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src
COPY Backend/ ./
RUN dotnet restore QueueBlind.API/QueueBlind.API.csproj
RUN dotnet publish QueueBlind.API/QueueBlind.API.csproj -c Release --no-restore -o /app
FROM mcr.microsoft.com/dotnet/aspnet:11.0
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet","QueueBlind.API.dll"]
