FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["Directory.Build.props", "."]
COPY ["src/LocalMind.Api/LocalMind.Api.csproj", "src/LocalMind.Api/"]
RUN dotnet restore "src/LocalMind.Api/LocalMind.Api.csproj"

COPY . .
RUN dotnet publish "src/LocalMind.Api/LocalMind.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
EXPOSE 8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "LocalMind.Api.dll"]
