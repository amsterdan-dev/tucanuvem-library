-- A group name can occupy 255 characters before the notification adds its suffix.
ALTER TABLE app.emails ALTER COLUMN subject TYPE text;
