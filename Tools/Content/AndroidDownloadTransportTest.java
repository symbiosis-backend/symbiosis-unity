import com.ozkullar.symbiosis.content.FullGameHttpTransport;
import java.io.IOException;
import java.lang.reflect.Constructor;
import java.lang.reflect.Proxy;
import java.net.SocketTimeoutException;
import javax.net.ssl.SSLException;

public final class AndroidDownloadTransportTest {
    private static FullGameHttpTransport candidate() throws Exception {
        Class<?> handle = Class.forName(FullGameHttpTransport.class.getName() + "$Handle");
        Object fake = Proxy.newProxyInstance(handle.getClassLoader(), new Class<?>[] { handle },
            (proxy, method, args) -> null);
        Constructor<?> constructor = FullGameHttpTransport.class.getDeclaredConstructor(handle, String.class);
        constructor.setAccessible(true);
        return (FullGameHttpTransport)constructor.newInstance(fake, "test engine");
    }

    public static void main(String[] args) throws Exception {
        FullGameHttpTransport transport = candidate();
        check(!transport.reportConnectionFailure(new SocketTimeoutException()), "one timeout must not switch");
        check(transport.reportConnectionFailure(new SocketTimeoutException()), "two timeouts switch once");
        check(transport.label().startsWith("legacy"), "fallback is observable");
        check(!transport.reportConnectionFailure(new SocketTimeoutException()), "already switched cannot switch again");
        transport = candidate();
        transport.reportConnectionFailure(new SocketTimeoutException());
        transport.reportConnectionSuccess();
        check(!transport.reportConnectionFailure(new SocketTimeoutException()), "success resets consecutive failures");
        check(!transport.reportConnectionFailure(new IOException("disk failure")), "storage failure is not a connection timeout");
        transport = candidate();
        SSLException certificateError = new SSLException("certificate rejected");
        certificateError.initCause(new SocketTimeoutException());
        check(!transport.reportConnectionFailure(certificateError), "TLS failure cannot trigger fallback");
        check(!transport.reportConnectionFailure(certificateError), "repeated TLS failure cannot trigger fallback");
        check(!transport.label().startsWith("legacy"), "TLS failure remains an explicit error");
        check(!FullGameHttpTransport.create(null).reportConnectionFailure(new SocketTimeoutException()),
            "legacy transport has no alternate engine to disable");
        System.out.println("Android transport fallback: focused tests passed (no Android network requests).");
    }

    private static void check(boolean ok, String message) {
        if (!ok) throw new AssertionError(message);
    }
}
