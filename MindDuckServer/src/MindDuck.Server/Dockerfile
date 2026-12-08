FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS base
WORKDIR /app
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080

FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src
COPY ["src/MindDuck.Contracts/MindDuck.Contracts.csproj", "src/MindDuck.Contracts/"]
COPY ["src/MindDuck.Rules/MindDuck.Rules.csproj", "src/MindDuck.Rules/"]
COPY ["src/MindDuck.Persistence/MindDuck.Persistence.csproj", "src/MindDuck.Persistence/"]
COPY ["src/MindDuck.Server/MindDuck.Server.csproj", "src/MindDuck.Server/"]
RUN dotnet restore "src/MindDuck.Server/MindDuck.Server.csproj"

COPY . .
WORKDIR /src/src/MindDuck.Server
RUN dotnet publish "MindDuck.Server.csproj" --configuration Release --output /app/publish --no-restore

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "MindDuck.Server.dll"]
