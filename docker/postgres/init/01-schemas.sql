-- Runs once, on first initialisation of an empty data volume.
-- Identity and Platform own separate schemas and never query each other's tables.
CREATE EXTENSION IF NOT EXISTS postgis;
CREATE SCHEMA IF NOT EXISTS identity;
CREATE SCHEMA IF NOT EXISTS platform;
