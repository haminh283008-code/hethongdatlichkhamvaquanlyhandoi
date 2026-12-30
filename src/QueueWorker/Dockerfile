FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/Shared/Shared.csproj src/Shared/
COPY src/QueueWorker/QueueWorker.csproj src/QueueWorker/
RUN dotnet restore src/QueueWorker/QueueWorker.csproj
COPY src/Shared/ src/Shared/
COPY src/QueueWorker/ src/QueueWorker/
RUN dotnet publish src/QueueWorker/QueueWorker.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "QueueWorker.dll"]