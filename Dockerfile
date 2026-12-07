FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY global.json Directory.Build.props dotnet-tools.json Viperball.DataServices.slnx ./
COPY src/Viperball.DataServices/Viperball.DataServices.csproj src/Viperball.DataServices/
COPY tests/Viperball.DataServices.Tests/Viperball.DataServices.Tests.csproj tests/Viperball.DataServices.Tests/
RUN dotnet restore Viperball.DataServices.slnx

COPY . .
RUN dotnet publish src/Viperball.DataServices/Viperball.DataServices.csproj \
    --configuration Release --no-restore --output /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
EXPOSE 8080
ENV ASPNETCORE_HTTP_PORTS=8080
COPY --from=build /app/publish .
COPY samples/creighton-at-marquette.json samples/creighton-at-marquette.json
USER $APP_UID
ENTRYPOINT ["dotnet", "Viperball.DataServices.dll"]
