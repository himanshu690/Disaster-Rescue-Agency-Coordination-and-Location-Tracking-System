FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY DisasterResponse.Api/DisasterResponse.Api.csproj DisasterResponse.Api/
RUN dotnet restore DisasterResponse.Api/DisasterResponse.Api.csproj

COPY DisasterResponse.Api/ DisasterResponse.Api/
RUN dotnet publish DisasterResponse.Api/DisasterResponse.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://0.0.0.0:8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "DisasterResponse.Api.dll"]
