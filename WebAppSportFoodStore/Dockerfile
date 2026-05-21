FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["WebAppSportFoodStore/WebAppSportFoodStore.csproj", "WebAppSportFoodStore/"]
COPY ["APISportFoodStore/APISportFoodStore.csproj", "APISportFoodStore/"]
RUN dotnet restore "WebAppSportFoodStore/WebAppSportFoodStore.csproj"
COPY APISportFoodStore/ APISportFoodStore/
COPY WebAppSportFoodStore/ WebAppSportFoodStore/
WORKDIR /src/WebAppSportFoodStore
RUN dotnet build "WebAppSportFoodStore.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "WebAppSportFoodStore.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "WebAppSportFoodStore.dll"]
