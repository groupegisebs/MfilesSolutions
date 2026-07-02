# Build stage
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY EmailCapturePro.slnx ./
COPY src/EmailCapturePro.Domain/EmailCapturePro.Domain.csproj src/EmailCapturePro.Domain/
COPY src/EmailCapturePro.Application/EmailCapturePro.Application.csproj src/EmailCapturePro.Application/
COPY src/EmailCapturePro.Infrastructure/EmailCapturePro.Infrastructure.csproj src/EmailCapturePro.Infrastructure/
COPY src/EmailCapturePro.Api/EmailCapturePro.Api.csproj src/EmailCapturePro.Api/
COPY src/EmailCapturePro.Worker/EmailCapturePro.Worker.csproj src/EmailCapturePro.Worker/

RUN dotnet restore src/EmailCapturePro.Api/EmailCapturePro.Api.csproj

COPY src/ ./src/
RUN dotnet publish src/EmailCapturePro.Api/EmailCapturePro.Api.csproj -c Release -o /app/api --no-restore
RUN dotnet publish src/EmailCapturePro.Worker/EmailCapturePro.Worker.csproj -c Release -o /app/worker --no-restore

# API runtime
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS api
WORKDIR /app
COPY --from=build /app/api ./
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
VOLUME ["/app/data/attachments"]
ENTRYPOINT ["dotnet", "EmailCapturePro.Api.dll"]

# Worker runtime
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS worker
WORKDIR /app
COPY --from=build /app/worker ./
VOLUME ["/app/data/attachments"]
ENTRYPOINT ["dotnet", "EmailCapturePro.Worker.dll"]
