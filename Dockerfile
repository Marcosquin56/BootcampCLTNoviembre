# Etapa de compilación
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Primero los proyectos, para aprovechar la caché del restore
COPY Directory.Build.props Directory.Packages.props ./
COPY src/BootcampCLTNoviembre.Domain/BootcampCLTNoviembre.Domain.csproj src/BootcampCLTNoviembre.Domain/
COPY src/BootcampCLTNoviembre.Application/BootcampCLTNoviembre.Application.csproj src/BootcampCLTNoviembre.Application/
COPY src/BootcampCLTNoviembre.Infrastructure/BootcampCLTNoviembre.Infrastructure.csproj src/BootcampCLTNoviembre.Infrastructure/
COPY src/BootcampCLTNoviembre.Api/BootcampCLTNoviembre.Api.csproj src/BootcampCLTNoviembre.Api/
RUN dotnet restore src/BootcampCLTNoviembre.Api/BootcampCLTNoviembre.Api.csproj

COPY src/ src/
RUN dotnet publish src/BootcampCLTNoviembre.Api/BootcampCLTNoviembre.Api.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

# Etapa final: solo el runtime de ASP.NET
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
COPY --from=build /app/publish .
USER $APP_UID
ENTRYPOINT ["dotnet", "BootcampCLTNoviembre.Api.dll"]
