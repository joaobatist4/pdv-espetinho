# Build de dentro de backend/ (docker compose usa build.context: ./backend)
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY src/PdvEspetinho.Domain/PdvEspetinho.Domain.csproj src/PdvEspetinho.Domain/
COPY src/PdvEspetinho.Application/PdvEspetinho.Application.csproj src/PdvEspetinho.Application/
COPY src/PdvEspetinho.Infra.Data/PdvEspetinho.Infra.Data.csproj src/PdvEspetinho.Infra.Data/
COPY src/PdvEspetinho.Infra.Services/PdvEspetinho.Infra.Services.csproj src/PdvEspetinho.Infra.Services/
COPY src/PdvEspetinho.QueryStack/PdvEspetinho.QueryStack.csproj src/PdvEspetinho.QueryStack/
COPY src/PdvEspetinho.Api/PdvEspetinho.Api.csproj src/PdvEspetinho.Api/
RUN dotnet restore src/PdvEspetinho.Api/PdvEspetinho.Api.csproj

COPY src/PdvEspetinho.Domain/ src/PdvEspetinho.Domain/
COPY src/PdvEspetinho.Application/ src/PdvEspetinho.Application/
COPY src/PdvEspetinho.Infra.Data/ src/PdvEspetinho.Infra.Data/
COPY src/PdvEspetinho.Infra.Services/ src/PdvEspetinho.Infra.Services/
COPY src/PdvEspetinho.QueryStack/ src/PdvEspetinho.QueryStack/
COPY src/PdvEspetinho.Api/ src/PdvEspetinho.Api/

RUN dotnet publish src/PdvEspetinho.Api/PdvEspetinho.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app .

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "PdvEspetinho.Api.dll"]
