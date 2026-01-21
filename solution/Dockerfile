FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build

WORKDIR /src

COPY solution/*.csproj ./solution/
COPY solution/*.sln ./solution/

WORKDIR /src/solution
RUN dotnet restore

WORKDIR /src
COPY solution/ ./solution/

WORKDIR /src/solution
RUN dotnet publish -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:8.0

WORKDIR /app

RUN apt-get update \
 && apt-get install -y --no-install-recommends curl \
 && rm -rf /var/lib/apt/lists/*

COPY --from=build /app/publish .

ENV SERVER_PORT=8080

EXPOSE 8080

ENTRYPOINT ["dotnet", "csharp.dll"]