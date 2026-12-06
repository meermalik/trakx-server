# The official postgis/postgis image has no arm64 build; this adds PostGIS from the PGDG repo built into the official image.
FROM postgres:17-bookworm
RUN apt-get update \
    && apt-get install -y --no-install-recommends postgresql-17-postgis-3 \
    && rm -rf /var/lib/apt/lists/*
