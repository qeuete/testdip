FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["APISportFoodStore/APISportFoodStore.csproj", "APISportFoodStore/"]
RUN dotnet restore "APISportFoodStore/APISportFoodStore.csproj"
COPY APISportFoodStore/ APISportFoodStore/
WORKDIR /src/APISportFoodStore
RUN dotnet build "APISportFoodStore.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "APISportFoodStore.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "APISportFoodStore.dll"]
