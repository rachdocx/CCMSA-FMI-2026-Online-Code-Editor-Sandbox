FROM ubuntu:24.04
RUN apt-get update && apt-get install -y --no-install-recommends \
    python3 gcc g++ libc6-dev openjdk-21-jre-headless nodejs \
    && rm -rf /var/lib/apt/lists/* \
    && useradd --uid 10001 --user-group --home-dir /workspace --create-home --shell /usr/sbin/nologin submission
ENV HOME=/workspace LANG=C.UTF-8
USER submission
WORKDIR /workspace
