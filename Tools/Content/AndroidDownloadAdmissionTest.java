import java.lang.reflect.Constructor;
import java.lang.reflect.Field;
import java.lang.reflect.Method;

public final class AndroidDownloadAdmissionTest {
    private static final long SECOND = 1_000_000_000L;
    private static final Class<?> STATE_CLASS;
    private static final Constructor<?> STATE_CONSTRUCTOR;
    private static final Constructor<?> ADMISSION_CONSTRUCTOR;
    private static final Method OBSERVE;
    private static final Method LIMIT;
    private static final Method REPORT_FAILURE;
    private static final Field BEST_LIMIT;

    static {
        try {
            String owner = "com.ozkullar.symbiosis.content.FullGameDownloadService";
            STATE_CLASS = Class.forName(owner + "$BatchState");
            STATE_CONSTRUCTOR = STATE_CLASS.getDeclaredConstructor(
                String.class, String.class, long.class, int.class);
            STATE_CONSTRUCTOR.setAccessible(true);
            Class<?> admissionClass = Class.forName(owner + "$AdaptiveAdmission");
            ADMISSION_CONSTRUCTOR = admissionClass.getDeclaredConstructor(STATE_CLASS);
            ADMISSION_CONSTRUCTOR.setAccessible(true);
            OBSERVE = admissionClass.getDeclaredMethod("observe",
                long.class, long.class, boolean.class, boolean.class, int.class);
            OBSERVE.setAccessible(true);
            LIMIT = admissionClass.getDeclaredMethod("limit");
            LIMIT.setAccessible(true);
            REPORT_FAILURE = admissionClass.getDeclaredMethod("reportNetworkFailure");
            REPORT_FAILURE.setAccessible(true);
            BEST_LIMIT = admissionClass.getDeclaredField("bestLimit");
            BEST_LIMIT.setAccessible(true);
        } catch (ReflectiveOperationException error) {
            throw new ExceptionInInitializerError(error);
        }
    }

    public static void main(String[] args) throws Exception {
        // Startup remains the deliberately quick 4 -> 6 -> 8 comparison.
        Object admission = newAdmission();
        baseline(admission, 600L);
        assertLimit(8, observe(admission, 900L, 12L * SECOND + 2L, 6),
            "lower six-connection window must still probe eight");
        assertLimit(8, observe(admission, 1860L, 20L * SECOND + 3L, 8),
            "eight should win after a 20% gain over the best four-window rate");
        assertBest(8, admission, "startup winner should be eight");

        // Cooldown retains the startup best instead of restarting the sawtooth at four.
        admission = newAdmission();
        baseline(admission, 600L);
        observe(admission, 1200L, 12L * SECOND + 2L, 6);
        assertLimit(4, observe(admission, 2016L, 20L * SECOND + 3L, 8),
            "flat trials must retain the best four-connection limit");
        assertLimit(4, observe(admission, 2016L, 41L * SECOND, 4),
            "cooldown must retain best four without restarting the startup ramp");

        // One locally fast candidate window is noise: the second slow window rolls back.
        admission = steadySixAtUpperProbe();
        assertLimit(8, observe(admission, 7320L, 81L * SECOND, 8),
            "first candidate gain must remain a trial");
        assertBest(6, admission, "one candidate spike must not replace best six");
        assertLimit(6, observe(admission, 8120L, 89L * SECOND, 8),
            "slow second candidate window must roll back six");
        assertBest(6, admission, "isolated spike must not change retained best");

        // Two independently complete candidate windows above hysteresis accept eight.
        admission = steadySixAtUpperProbe();
        assertLimit(8, observe(admission, 7200L, 81L * SECOND, 8),
            "first sustained gain must remain provisional");
        assertLimit(8, observe(admission, 8280L, 89L * SECOND, 8),
            "second sustained gain should retain eight");
        assertBest(8, admission, "two candidate gains should replace best six");

        // Sustained degradation at six probes four, but promotion still requires two
        // complete good candidate windows.
        admission = steadySixAfterCooldown();
        observe(admission, 2344L, 49L * SECOND, 6);
        assertLimit(4, observe(admission, 2408L, 57L * SECOND, 6),
            "two degraded six windows should probe four");
        assertLimit(4, observe(admission, 2568L, 65L * SECOND, 4),
            "first good four-window must remain provisional");
        assertBest(6, admission, "one lower-neighbor gain must not replace six");
        assertLimit(4, observe(admission, 2728L, 73L * SECOND, 4),
            "second good four-window should retain four");
        assertBest(4, admission, "two lower-neighbor gains should replace six");

        // A network failure during a candidate trial preempts it, halves the current
        // admission and enters cooldown; the provisional candidate is never committed.
        admission = steadySixAtUpperProbe();
        observe(admission, 7200L, 81L * SECOND, 8);
        REPORT_FAILURE.invoke(null);
        assertLimit(4, currentLimit(admission), "failure during eight trial should halve to four");
        assertBest(4, admission, "failure must discard the provisional candidate");
        long failureBase = System.nanoTime();
        assertLimit(4, observe(admission, 7200L, failureBase + 21L * SECOND, 4),
            "failure cooldown should return to halved best");

        // Failures halve admission and preserve cooldown. Healthy saturated windows can
        // recover from the floor only after two good candidate windows.
        admission = newAdmission();
        REPORT_FAILURE.invoke(null);
        assertLimit(2, currentLimit(admission), "first failure should halve four");
        REPORT_FAILURE.invoke(null);
        assertLimit(1, currentLimit(admission), "second failure should reach floor one");
        long recoveryBase = System.nanoTime();
        observe(admission, 0L, recoveryBase + 21L * SECOND, 1);
        observe(admission, 80L, recoveryBase + 29L * SECOND, 1);
        assertLimit(2, observe(admission, 160L, recoveryBase + 37L * SECOND, 1),
            "healthy floor windows should probe two after failure cooldown");
        assertLimit(2, observe(admission, 320L, recoveryBase + 45L * SECOND, 2),
            "first recovery window should remain provisional");
        assertBest(1, admission, "one recovery window must not replace floor best");
        assertLimit(2, observe(admission, 480L, recoveryBase + 53L * SECOND, 2),
            "second recovery gain should retain two");
        assertBest(2, admission, "two recovery gains should replace floor best");

        // A stalled link is not a throughput gain, even when its baseline is zero.
        admission = newAdmission();
        baseline(admission, 0L);
        observe(admission, 0L, 12L * SECOND + 2L, 6);
        observe(admission, 0L, 20L * SECOND + 3L, 8);
        observe(admission, 0L, 41L * SECOND, 8);
        observe(admission, 0L, 49L * SECOND, 8);
        observe(admission, 0L, 57L * SECOND, 8);
        observe(admission, 0L, 65L * SECOND, 8);
        observe(admission, 0L, 73L * SECOND, 8);
        observe(admission, 0L, 81L * SECOND, 6);
        observe(admission, 0L, 89L * SECOND, 6);
        assertBest(8, admission, "zero-byte windows cannot win against a zero baseline");

        System.out.println("Android download admission: focused tests passed.");
    }

    private static Object newAdmission() throws Exception {
        Object state = STATE_CONSTRUCTOR.newInstance("running", "", 1L, 1);
        return ADMISSION_CONSTRUCTOR.newInstance(state);
    }

    private static Object steadySixAfterCooldown() throws Exception {
        Object admission = newAdmission();
        baseline(admission, 600L);
        observe(admission, 1320L, 12L * SECOND + 2L, 6);
        observe(admission, 2280L, 20L * SECOND + 3L, 8);
        assertBest(6, admission, "six should win startup comparison");
        observe(admission, 2280L, 41L * SECOND, 6);
        return admission;
    }

    private static Object steadySixAtUpperProbe() throws Exception {
        Object admission = steadySixAfterCooldown();
        observe(admission, 3240L, 49L * SECOND, 6);
        observe(admission, 4200L, 57L * SECOND, 6);
        observe(admission, 5160L, 65L * SECOND, 6);
        assertLimit(8, observe(admission, 6120L, 73L * SECOND, 6),
            "steady six should eventually probe eight");
        return admission;
    }

    private static void baseline(Object admission, long wireAtSixSeconds) throws Exception {
        observe(admission, 0L, 1L, 4);
        assertLimit(6, observe(admission, wireAtSixSeconds, 6L * SECOND + 1L, 4),
            "four-connection baseline must open the six-connection window");
    }

    private static int observe(Object admission, long wireBytes, long now, int active)
        throws Exception {
        OBSERVE.invoke(admission, wireBytes, now, true, true, active);
        return currentLimit(admission);
    }

    private static int currentLimit(Object admission) throws Exception {
        return (Integer) LIMIT.invoke(admission);
    }

    private static void assertBest(int expected, Object admission, String message)
        throws Exception {
        int actual = (Integer) BEST_LIMIT.get(admission);
        if (expected != actual) {
            throw new AssertionError(message + ": expected=" + expected + " actual=" + actual);
        }
    }

    private static void assertLimit(int expected, int actual, String message) {
        if (expected != actual) {
            throw new AssertionError(message + ": expected=" + expected + " actual=" + actual);
        }
    }
}

