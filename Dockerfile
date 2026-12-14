# ---------- Stage 1: build the project with the .NET 10 SDK ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore NuGet packages first (cached between builds)
COPY CampusConnect.API.csproj .
RUN dotnet restore

# Copy the rest of the source code and publish a Release build
COPY . .
RUN dotnet publish CampusConnect.API.csproj -c Release -o /app/publish --no-restore

# ---------- Stage 2: run it with the smaller ASP.NET runtime ----------
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app/publish .

# Start with the instructor's SQLite database (Admin account, courses, timetable)
COPY --from=build /src/campusconnect.db ./campusconnect.db

# Render sends traffic to port 10000
ENV ASPNETCORE_HTTP_PORTS=10000
EXPOSE 10000

ENTRYPOINT ["dotnet", "CampusConnect.API.dll"]
