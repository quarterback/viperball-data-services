CREATE SCHEMA research;
GO
CREATE SCHEMA gold;
GO

CREATE TABLE research.games (
    game_id UNIQUEIDENTIFIER NOT NULL,
    source_system NVARCHAR(80) NOT NULL,
    source_key NVARCHAR(300) NOT NULL,
    payload_hash NVARCHAR(64) NOT NULL,
    season INT NULL,
    week INT NULL,
    home_team NVARCHAR(200) NOT NULL,
    away_team NVARCHAR(200) NOT NULL,
    home_score DECIMAL(18,4) NOT NULL,
    away_score DECIMAL(18,4) NOT NULL,
    status NVARCHAR(40) NOT NULL,
    imported_at DATETIME2(6) NOT NULL,
    certified_at DATETIME2(6) NULL,
    certified_by NVARCHAR(200) NULL
);
GO

CREATE TABLE research.team_game_stats (
    game_id UNIQUEIDENTIFIER NOT NULL,
    side NVARCHAR(10) NOT NULL,
    team_name NVARCHAR(200) NOT NULL,
    total_yards DECIMAL(18,4) NOT NULL,
    rushing_yards DECIMAL(18,4) NOT NULL,
    kick_pass_yards DECIMAL(18,4) NOT NULL,
    total_plays INT NOT NULL,
    touchdowns INT NOT NULL,
    lateral_chains INT NOT NULL,
    successful_laterals INT NOT NULL,
    drop_kicks_made INT NOT NULL,
    drop_kicks_attempted INT NOT NULL,
    place_kicks_made INT NOT NULL,
    place_kicks_attempted INT NOT NULL,
    kick_passes_attempted INT NOT NULL,
    kick_passes_completed INT NOT NULL,
    lateral_efficiency DECIMAL(18,4) NOT NULL,
    epa_per_play DECIMAL(18,4) NOT NULL
);
GO

CREATE TABLE research.plays (
    game_id UNIQUEIDENTIFIER NOT NULL,
    play_number INT NOT NULL,
    quarter INT NOT NULL,
    possession NVARCHAR(40) NOT NULL,
    down INT NULL,
    yards_to_go INT NULL,
    play_type NVARCHAR(80) NOT NULL,
    play_family NVARCHAR(80) NOT NULL,
    yards DECIMAL(18,4) NOT NULL,
    result NVARCHAR(100) NOT NULL,
    home_score DECIMAL(18,4) NULL,
    away_score DECIMAL(18,4) NULL,
    home_score_delta DECIMAL(18,4) NOT NULL,
    away_score_delta DECIMAL(18,4) NOT NULL,
    expected_points_added DECIMAL(18,4) NULL
);
GO

CREATE TABLE research.record_exceptions (
    exception_id UNIQUEIDENTIFIER NOT NULL,
    game_id UNIQUEIDENTIFIER NOT NULL,
    code NVARCHAR(80) NOT NULL,
    severity NVARCHAR(20) NOT NULL,
    status NVARCHAR(20) NOT NULL,
    created_at DATETIME2(6) NOT NULL,
    closed_at DATETIME2(6) NULL
);
GO
