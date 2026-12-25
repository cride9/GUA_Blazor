# Everything GUA and Story Studio need, except the models: those go to the volume at /data on the first start.
FROM mcr.microsoft.com/dotnet/aspnet:10.0-noble AS base
SHELL ["/bin/bash", "-eo", "pipefail", "-c"]
ARG LLAMA=b13710
ARG UV=0.14.0
RUN apt-get update \
 && apt-get install -y --no-install-recommends curl ffmpeg git libgomp1 procps unzip zip \
 && curl -fsSLo /tmp/chrome.deb https://dl.google.com/linux/direct/google-chrome-stable_current_amd64.deb \
 && apt-get install -y --no-install-recommends /tmp/chrome.deb \
 && rm -rf /tmp/chrome.deb /var/lib/apt/lists/*
RUN mkdir /opt/llama \
 && for part in llama cudart-llama; do curl -fsSL https://github.com/ggml-org/llama.cpp/releases/download/$LLAMA/$part-$LLAMA-bin-ubuntu-cuda-12.8-x64.tar.gz | tar -xz -C /opt/llama --strip-components 1; done \
 && curl -fsSL https://github.com/astral-sh/uv/releases/download/$UV/uv-x86_64-unknown-linux-gnu.tar.gz | tar -xz -C /usr/local/bin --strip-components 1
# The card has no WebGL in a container, so Chrome draws on the processor. It runs as root here, which its own sandbox does not allow.
ENV PATH=/opt/llama:$PATH \
    NVIDIA_DRIVER_CAPABILITIES=compute,utility,video \
    ASPNETCORE_HTTP_PORTS=5168 \
    GUA_BROWSER=chrome \
    StoryStudio__SetupFolder=/data \
    StoryStudio__BrowserArgs="--no-sandbox --use-angle=swiftshader --enable-unsafe-swiftshader"
EXPOSE 5168
VOLUME /data
WORKDIR /app

FROM mcr.microsoft.com/dotnet/sdk:10.0-noble AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY GUA_Blazor.csproj .
COPY StoryStudio/StoryStudio.csproj StoryStudio/
RUN dotnet restore GUA_Blazor.csproj
COPY . .
RUN dotnet publish GUA_Blazor.csproj -c $BUILD_CONFIGURATION -o /app -p:UseAppHost=false

FROM base AS final
COPY --from=build /app .
ENTRYPOINT ["dotnet", "GUA_Blazor.dll"]
