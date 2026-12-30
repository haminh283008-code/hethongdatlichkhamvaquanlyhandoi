FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/Shared/Shared.csproj src/Shared/
COPY src/AppointmentApi/AppointmentApi.csproj src/AppointmentApi/
RUN dotnet restore src/AppointmentApi/AppointmentApi.csproj
COPY src/Shared/ src/Shared/
COPY src/AppointmentApi/ src/AppointmentApi/
RUN dotnet publish src/AppointmentApi/AppointmentApi.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "AppointmentApi.dll"]