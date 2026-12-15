FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/Replay.Api/Replay.Api.csproj ./Replay.Api/
RUN dotnet restore ./Replay.Api/Replay.Api.csproj
COPY src/Replay.Api/ ./Replay.Api/
RUN dotnet publish ./Replay.Api/Replay.Api.csproj -c Release -o /out --no-restore
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /out .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "Replay.Api.dll"]
