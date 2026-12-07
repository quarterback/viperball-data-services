CREATE OR ALTER VIEW gold.games AS
SELECT game_id, source_system, source_key, payload_hash, season, week,
       home_team, away_team, home_score, away_score, imported_at, certified_at
FROM research.games
WHERE certified_at IS NOT NULL;
GO

CREATE OR ALTER VIEW gold.team_game_stats AS
SELECT g.season, g.week, g.game_id, g.home_team, g.away_team,
       g.home_score, g.away_score, t.side, t.team_name,
       CASE WHEN t.side = 'Home' THEN g.home_score ELSE g.away_score END AS points_for,
       CASE WHEN t.side = 'Home' THEN g.away_score ELSE g.home_score END AS points_against,
       t.total_yards, t.rushing_yards, t.kick_pass_yards, t.total_plays,
       t.touchdowns, t.lateral_chains, t.successful_laterals,
       t.drop_kicks_made, t.drop_kicks_attempted,
       t.place_kicks_made, t.place_kicks_attempted,
       t.kick_passes_attempted, t.kick_passes_completed,
       t.lateral_efficiency, t.epa_per_play
FROM research.team_game_stats AS t
INNER JOIN gold.games AS g ON g.game_id = t.game_id;
GO

CREATE OR ALTER VIEW gold.play_family_outcomes AS
SELECT g.season, p.play_family, p.result,
       COUNT_BIG(*) AS plays,
       SUM(p.yards) AS yards,
       AVG(CAST(p.yards AS DECIMAL(18,4))) AS yards_per_play,
       SUM(COALESCE(p.expected_points_added, 0)) AS expected_points_added
FROM research.plays AS p
INNER JOIN gold.games AS g ON g.game_id = p.game_id
GROUP BY g.season, p.play_family, p.result;
GO

CREATE OR ALTER VIEW gold.kicking_value AS
SELECT g.season, t.team_name,
       SUM(t.drop_kicks_made) AS drop_kicks_made,
       SUM(t.drop_kicks_attempted) AS drop_kicks_attempted,
       CASE WHEN SUM(t.drop_kicks_attempted) = 0 THEN NULL
            ELSE CAST(5.0 * SUM(t.drop_kicks_made) / SUM(t.drop_kicks_attempted) AS DECIMAL(18,4)) END AS drop_kick_points_per_attempt,
       SUM(t.place_kicks_made) AS place_kicks_made,
       SUM(t.place_kicks_attempted) AS place_kicks_attempted,
       CASE WHEN SUM(t.place_kicks_attempted) = 0 THEN NULL
            ELSE CAST(3.0 * SUM(t.place_kicks_made) / SUM(t.place_kicks_attempted) AS DECIMAL(18,4)) END AS place_kick_points_per_attempt
FROM research.team_game_stats AS t
INNER JOIN gold.games AS g ON g.game_id = t.game_id
GROUP BY g.season, t.team_name;
GO

CREATE OR ALTER VIEW gold.down_conversions AS
SELECT g.season, p.possession, p.down,
       COUNT_BIG(*) AS attempts,
       SUM(CASE WHEN p.result IN ('touchdown', 'conversion', 'first_down') THEN 1 ELSE 0 END) AS converted,
       AVG(CASE WHEN p.result IN ('touchdown', 'conversion', 'first_down') THEN 1.0 ELSE 0.0 END) AS conversion_rate
FROM research.plays AS p
INNER JOIN gold.games AS g ON g.game_id = p.game_id
WHERE p.down IS NOT NULL
GROUP BY g.season, p.possession, p.down;
GO
