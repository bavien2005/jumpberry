using System;
using System.Collections.Generic;
using PixelAdventure.Gameplay;
using PixelAdventure.Monetization;

namespace PixelAdventure.Services
{
    public static class JumpberryRemoteParameters
    {
        public const string Enabled = "jumpberry_remote_enabled";
        public const string MoveSpeed = "ch1_move_speed";
        public const string JumpSpeed = "ch1_jump_speed";
        public const string Acceleration = "ch1_acceleration";
        public const string GravityScale = "ch1_gravity_scale";
        public const string MaxFallSpeed = "ch1_max_fall_speed";
        public const string JumpBufferSeconds = "ch1_jump_buffer_seconds";
        public const string CoyoteTimeSeconds = "ch1_coyote_time_seconds";
        public const string JumpCutMultiplier = "ch1_jump_cut_multiplier";
        public const string WallJumpPushSpeed = "ch1_wall_jump_push_speed";
        public const string WallJumpLockSeconds = "ch1_wall_jump_lock_seconds";
        public const string WallSlideSpeed = "ch1_wall_slide_speed";
        public const string WallSlideGravityScale = "ch1_wall_slide_gravity_scale";
        public const string AutoRun = "ch1_auto_run";
        public const string AllowDoubleJump = "ch1_allow_double_jump";
        public const string AllowWallJump = "ch1_allow_wall_jump";
        public const string Chapter2AllowDoubleJump = "ch2_allow_double_jump";

        public static readonly IReadOnlyList<string> Booleans = Array.AsReadOnly(new[]
        {
            AutoRun,
            AllowDoubleJump,
            AllowWallJump,
            Chapter2AllowDoubleJump,
            "ads_enabled",
            "ads_character_trials_enabled"
        });

        public sealed class FloatParameter
        {
            public readonly string Key;
            public readonly double Minimum;
            public readonly double Maximum;
            public readonly float Default;
            public FloatParameter(string key, double minimum, double maximum, float fallback)
            { Key = key; Minimum = minimum; Maximum = maximum; Default = fallback; }
            public bool TryValidate(double value, out float result)
            {
                result = 0;
                if (double.IsNaN(value) || double.IsInfinity(value) || value < Minimum || value > Maximum)
                    return false;
                result = (float)value;
                return true;
            }
        }

        public static readonly IReadOnlyList<FloatParameter> Floats = Array.AsReadOnly(new[]
        {
            new FloatParameter("ads_levels_per_interstitial", 1, 20, 3),
            new FloatParameter("ads_interstitial_cooldown_seconds", 30, 900, 120),
            new FloatParameter("ads_deaths_before_revive", 0, 30, 3),
            new FloatParameter("ads_revives_per_attempt", 0, 3, 1),
            new FloatParameter(MoveSpeed, 0.1, 5, 1.5f),
            new FloatParameter(JumpSpeed, 1, 12, 6),
            new FloatParameter(Acceleration, 1, 100, 18),
            new FloatParameter(GravityScale, 0.1, 10, 2.2f),
            new FloatParameter(MaxFallSpeed, 0.1, 30, 7f),
            new FloatParameter(JumpBufferSeconds, 0, 0.5, 0.12f),
            new FloatParameter(CoyoteTimeSeconds, 0, 0.5, 0.1f),
            new FloatParameter(JumpCutMultiplier, 0, 1, 0.5f),
            new FloatParameter(WallJumpPushSpeed, 0, 10, 2.2f),
            new FloatParameter(WallJumpLockSeconds, 0, 1, 0.16f),
            new FloatParameter(WallSlideSpeed, 0, 10, 0.9f),
            new FloatParameter(WallSlideGravityScale, 0, 10, 0f),
            new FloatParameter("ch1_left_button_scale", 0.5f, 1.5f, 1),
            new FloatParameter("ch1_left_button_offset_x", -150, 150, 0),
            new FloatParameter("ch1_left_button_offset_y", -150, 150, 0),
            new FloatParameter("ch1_right_button_scale", 0.5f, 1.5f, 1),
            new FloatParameter("ch1_right_button_offset_x", -150, 150, 0),
            new FloatParameter("ch1_right_button_offset_y", -150, 150, 0),
            new FloatParameter("ch1_jump_button_scale", 0.5f, 1.5f, 1),
            new FloatParameter("ch1_jump_button_offset_x", -150, 150, 0),
            new FloatParameter("ch1_jump_button_offset_y", -150, 150, 0)
        });

        public static Dictionary<string, object> Defaults(PlayerMovementSettings movement, PlayerMovementSettings chapter2Movement = null)
        {
            var values = new Dictionary<string, object>
            {
                [Enabled] = true,
                [AutoRun] = movement != null && movement.AutoRun,
                [AllowDoubleJump] = movement != null && movement.AllowDoubleJump,
                [AllowWallJump] = movement != null && movement.AllowWallJump,
                [Chapter2AllowDoubleJump] = chapter2Movement == null || chapter2Movement.AllowDoubleJump
            };
            foreach (FloatParameter parameter in Floats) values[parameter.Key] = parameter.Default;
            if (movement != null)
            {
                values[MoveSpeed] = movement.MoveSpeed;
                values[JumpSpeed] = movement.JumpSpeed;
                values[Acceleration] = movement.Acceleration;
                values[GravityScale] = movement.GravityScale;
                values[MaxFallSpeed] = movement.MaxFallSpeed;
                values[JumpBufferSeconds] = movement.JumpBufferSeconds;
                values[CoyoteTimeSeconds] = movement.CoyoteTimeSeconds;
                values[JumpCutMultiplier] = movement.JumpCutMultiplier;
                values[WallJumpPushSpeed] = movement.WallJumpPushSpeed;
                values[WallJumpLockSeconds] = movement.WallJumpLockSeconds;
                values[WallSlideSpeed] = movement.WallSlideSpeed;
                values[WallSlideGravityScale] = movement.WallSlideGravityScale;
            }
            var ads = JumpberryAdsSettings.Load();
            values["ads_enabled"] = ads == null || ads.adsEnabled;
            values["ads_character_trials_enabled"] = ads == null || ads.characterTrialsEnabled;
            values["ads_levels_per_interstitial"] = ads != null ? ads.completedLevelsPerInterstitial : 3;
            values["ads_interstitial_cooldown_seconds"] = ads != null ? ads.interstitialCooldownSeconds : 120;
            values["ads_deaths_before_revive"] = ads != null ? ads.deathsBeforeReviveOffer : 3;
            values["ads_revives_per_attempt"] = ads != null ? ads.revivesPerAttempt : 1;
            return values;
        }
    }
}
